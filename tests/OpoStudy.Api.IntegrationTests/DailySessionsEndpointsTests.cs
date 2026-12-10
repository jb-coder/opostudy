using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class DailySessionsEndpointsTests(ApiFactory factory)
{
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);
    private static readonly Uri GoalUri = new("/api/v1/me/daily-goal", UriKind.Relative);
    private static readonly Uri StreakUri = new("/api/v1/me/streak", UriKind.Relative);

    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 1, 15);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri SessionUri(Guid examId) => new($"/api/v1/me/exams/{examId}/daily-session", UriKind.Relative);

    // ---- Authorization and 404 ----

    [Fact]
    public async Task DailySessionEndpoints_WithoutToken_Return401()
    {
        using var client = factory.CreateClient();
        var uri = SessionUri(Guid.NewGuid());

        (await client.GetAsync(uri, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostAsync(uri, null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DailySessionEndpoints_UnknownOrInactiveExam_Return404ExamNotFound()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        foreach (var examId in new[] { Guid.NewGuid(), content.InactiveExam.Id })
        {
            await (await client.GetAsync(SessionUri(examId), Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
            await (await client.PostAsync(SessionUri(examId), null, Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
        }
    }

    // ---- GET ----

    [Fact]
    public async Task GetDailySession_NewUser_IsMadeOfUnseenQuestionsOfTheExam()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var session = await GetAsync(client, content.Exam.Id);

        session.ExamId.ShouldBe(content.Exam.Id);
        session.Today.ShouldBe(Today);
        session.Size.ShouldBe(10);
        session.DailyGoal.ShouldBe(10);
        session.QuestionCount.ShouldBe(7);
        session.UnseenCount.ShouldBe(7);
        (session.DueCount + session.MistakeCount + session.PracticeCount).ShouldBe(0);
        session.AnsweredToday.ShouldBe(0);
        session.GoalMetToday.ShouldBeFalse();
        session.Items.ShouldAllBe(i => i.Source == "Unseen");
        var expected = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).ToDictionary(q => q.Id, q => q.TopicId!.Value);
        session.Items.ToDictionary(i => i.QuestionId, i => i.TopicId).ShouldBe(expected, ignoreOrder: true);
    }

    [Fact]
    public async Task GetDailySession_SmallGoal_LimitsTheSessionAndAlternatesTheWeakestTopics()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        await SetGoalAsync(client, 5);

        var session = await GetAsync(client, content.Exam.Id);

        session.Size.ShouldBe(5);
        session.QuestionCount.ShouldBe(5);
        // Both topics are equally unstarted, so they are taken in turns: 3 from the first and 2 from the second.
        session.Items.Count(i => i.TopicId == content.Topic1.Id).ShouldBe(3);
        session.Items.Count(i => i.TopicId == content.Topic2.Id).ShouldBe(2);
    }

    [Fact]
    public async Task GetDailySession_WithDueReviewsAndMistakes_PrioritizesAndCountsEachOnce()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var me = await GetMeAsync(client);
        var t1 = content.ActiveQuestionsOf(content.Topic1).ToList();
        var t2 = content.ActiveQuestionsOf(content.Topic2).ToList();

        // t1[0]: wrong and due today (counts as due); t1[1]: wrong, not due (mistake); t2[0]: right, due in the future (not due, so practice).
        await SeedAttemptAsync(me.Id, content.Exam.Id, [(t1[0], false), (t1[1], false), (t2[0], true)]);
        await SeedScheduleAsync(me.Id, t1[0].Id, dueOn: Today);
        await SeedScheduleAsync(me.Id, t2[0].Id, dueOn: Today.AddDays(3));

        var session = await GetAsync(client, content.Exam.Id);

        session.DueCount.ShouldBe(1);
        session.MistakeCount.ShouldBe(1);
        session.UnseenCount.ShouldBe(4);
        // The session is shorter than its size, so the seen question that is not due fills it up.
        session.PracticeCount.ShouldBe(1);
        session.QuestionCount.ShouldBe(7);
        session.Items[0].QuestionId.ShouldBe(t1[0].Id);
        session.Items[0].Source.ShouldBe("Due");
        session.Items[1].QuestionId.ShouldBe(t1[1].Id);
        session.Items[1].Source.ShouldBe("Mistake");
        session.Items.Skip(2).Take(4).ShouldAllBe(i => i.Source == "Unseen");
        session.Items[^1].QuestionId.ShouldBe(t2[0].Id);
        session.Items[^1].Source.ShouldBe("Practice");
        session.AnsweredToday.ShouldBe(0);
    }

    [Fact]
    public async Task GetDailySession_WithExamDateAndBiggerSuggestedGoal_UsesTheSuggestedSize()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        await SetGoalAsync(client, 5);

        (await GetAsync(client, content.Exam.Id)).Size.ShouldBe(5);

        // 7 pending questions in 1 day: suggested goal 7, above the daily goal of 5.
        (await client.PutAsJsonAsync(new Uri($"/api/v1/me/exams/{content.Exam.Id}/exam-date", UriKind.Relative), new UpdateExamDateRequest(Today.AddDays(1)), Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        var session = await GetAsync(client, content.Exam.Id);

        session.Size.ShouldBe(7);
        session.QuestionCount.ShouldBe(7);
        session.DailyGoal.ShouldBe(5);
    }

    [Fact]
    public async Task GetDailySession_EverythingSeen_CompletesWithPractice()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var me = await GetMeAsync(client);
        var all = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).Select(q => (q, true)).ToArray();
        await SeedAttemptAsync(me.Id, content.Exam.Id, all);

        var session = await GetAsync(client, content.Exam.Id);

        session.UnseenCount.ShouldBe(0);
        session.PracticeCount.ShouldBe(7);
        session.QuestionCount.ShouldBe(7);
        session.Items.ShouldAllBe(i => i.Source == "Practice");
    }

    [Fact]
    public async Task GetDailySession_DueReviewsThatAreAlsoMistakes_CountsThemOnceAndCompletesWithPractice()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        await SetGoalAsync(client, 5);
        var me = await GetMeAsync(client);
        var all = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).ToList();
        var wrong = all.Take(3).ToList();

        // 3 wrong and due today (due and mistakes at once: 6 if counted twice, above the size of 5); the rest right and not due.
        await SeedAttemptAsync(me.Id, content.Exam.Id, [.. all.Select(q => (q, !wrong.Contains(q)))]);
        foreach (var question in all)
        {
            await SeedScheduleAsync(me.Id, question.Id, dueOn: wrong.Contains(question) ? Today : Today.AddDays(3));
        }

        var session = await GetAsync(client, content.Exam.Id);

        session.DueCount.ShouldBe(3);
        session.MistakeCount.ShouldBe(0);
        session.UnseenCount.ShouldBe(0);
        session.PracticeCount.ShouldBe(2);
        session.QuestionCount.ShouldBe(5);
    }

    [Fact]
    public async Task GetDailySession_OtherUsersData_DoesNotInfluence()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var alice = ApiFactory.CreateClientFor(host, NewUid());
        using var bob = ApiFactory.CreateClientFor(host, NewUid());
        var aliceMe = await GetMeAsync(alice);
        var t1 = content.ActiveQuestionsOf(content.Topic1).ToList();
        await SeedAttemptAsync(aliceMe.Id, content.Exam.Id, [(t1[0], false), (t1[1], true)]);
        await SeedScheduleAsync(aliceMe.Id, t1[0].Id, dueOn: Today);

        var bobSession = await GetAsync(bob, content.Exam.Id);

        bobSession.DueCount.ShouldBe(0);
        bobSession.MistakeCount.ShouldBe(0);
        bobSession.UnseenCount.ShouldBe(7);
    }

    // ---- POST ----

    [Fact]
    public async Task CreateDailySession_WithQuestions_CreatesTheQuizInPlanOrder()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var me = await GetMeAsync(client);
        var t1 = content.ActiveQuestionsOf(content.Topic1).ToList();
        await SeedAttemptAsync(me.Id, content.Exam.Id, [(t1[0], false), (t1[1], false)]);
        await SeedScheduleAsync(me.Id, t1[0].Id, dueOn: Today.AddDays(-2));

        var response = await client.PostAsync(SessionUri(content.Exam.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        quiz.ShouldNotBeNull();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/quizzes/{quiz.Id}");
        quiz.Mode.ShouldBe("DailySession");
        quiz.TopicId.ShouldBeNull();
        quiz.ExamId.ShouldBe(content.Exam.Id);
        quiz.Questions.Count.ShouldBe(7);
        quiz.Questions.ShouldAllBe(q => q.Feedback == null);
        // Due, then mistake, then the unseen ones.
        quiz.Questions[0].QuestionId.ShouldBe(t1[0].Id);
        quiz.Questions[1].QuestionId.ShouldBe(t1[1].Id);
        quiz.Questions.Select(q => q.Order).ShouldBe(Enumerable.Range(0, 7));

        var fetched = await client.GetFromJsonAsync<QuizResponse>(new Uri($"/api/v1/quizzes/{quiz.Id}", UriKind.Relative), Ct);
        fetched!.Mode.ShouldBe("DailySession");
    }

    [Fact]
    public async Task CreateDailySession_ExamWithoutActiveQuestions_Returns422NoQuestions()
    {
        var exam = Exam.Create($"empty-{Guid.NewGuid():N}", "Empty exam", "Test organization", "C1");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            db.Add(exam);
            await db.SaveChangesAsync(Ct);
        }

        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var preview = await GetAsync(client, exam.Id);
        preview.QuestionCount.ShouldBe(0);
        preview.Items.ShouldBeEmpty();

        var response = await client.PostAsync(SessionUri(exam.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "daily_session.no_questions");
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("No hay preguntas disponibles para estudiar hoy.");
    }

    [Fact]
    public async Task CreateDailySession_AnsweringTheGoal_MeetsTheDailyGoal()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        await SetGoalAsync(client, 5);

        var quiz = await (await client.PostAsync(SessionUri(content.Exam.Id), null, Ct)).Content.ReadFromJsonAsync<QuizResponse>(Ct);

        quiz.ShouldNotBeNull();
        quiz.Questions.Count.ShouldBe(5);
        foreach (var question in quiz.Questions)
        {
            var answer = await client.PostAsJsonAsync(
                new Uri($"/api/v1/quizzes/{quiz.Id}/answers", UriKind.Relative),
                new SubmitAnswerRequest(question.QuestionId, content.Questions[question.QuestionId].CorrectOption.Id),
                Ct);
            answer.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var streak = await client.GetFromJsonAsync<StreakResponse>(StreakUri, Ct);
        streak!.GoalMetToday.ShouldBeTrue();
        streak.AnsweredToday.ShouldBe(5);
        var session = await GetAsync(client, content.Exam.Id);
        session.GoalMetToday.ShouldBeTrue();
        session.AnsweredToday.ShouldBe(5);
        // The answered questions are not new anymore: only the other 2 are left.
        session.UnseenCount.ShouldBe(2);
    }

    // ---- Helpers ----

    private WebApplicationFactory<Program> WithTime(FakeTimeProvider time) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(time);
        }));

    private static async Task<DailySessionResponse> GetAsync(HttpClient client, Guid examId)
    {
        var session = await client.GetFromJsonAsync<DailySessionResponse>(SessionUri(examId), Ct);
        return session ?? throw new InvalidOperationException("The daily session response was empty.");
    }

    private static async Task<UserProfileResponse> GetMeAsync(HttpClient client) =>
        await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct) ?? throw new InvalidOperationException("Empty profile.");

    private static async Task SetGoalAsync(HttpClient client, int goal)
    {
        var response = await client.PutAsJsonAsync(GoalUri, new UpdateDailyGoalRequest(goal), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task SeedAttemptAsync(Guid userId, Guid examId, (Question Question, bool Correct)[] answers)
    {
        var startedAt = Now.AddHours(-1);
        var attempt = QuizAttempt.Create(userId, examId, null, QuizMode.Random, [.. answers.Select(a => a.Question.Id)], startedAt);
        for (var i = 0; i < answers.Length; i++)
        {
            var (question, correct) = answers[i];
            attempt.Answer(question, question.Options.First(o => o.IsCorrect == correct).Id, startedAt.AddSeconds(i));
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(attempt);
        await db.SaveChangesAsync(Ct);
    }

    private async Task SeedScheduleAsync(Guid userId, Guid questionId, DateOnly dueOn)
    {
        // Start() schedules a wrong answer for the next day.
        var schedule = ReviewSchedule.Start(userId, questionId, ReviewRating.Again, dueOn.AddDays(-1), Now.AddDays(-1), 0.9);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(schedule);
        await db.SaveChangesAsync(Ct);
    }
}
