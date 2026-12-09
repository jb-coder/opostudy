using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class StudyPlansEndpointsTests(ApiFactory factory)
{
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);

    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 1, 15);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri PlanUri(Guid examId) => new($"/api/v1/me/exams/{examId}/study-plan", UriKind.Relative);

    private static Uri DateUri(Guid examId) => new($"/api/v1/me/exams/{examId}/exam-date", UriKind.Relative);

    // ---- Authorization and 404 ----

    [Fact]
    public async Task StudyPlanEndpoints_WithoutToken_Return401()
    {
        using var client = factory.CreateClient();
        var examId = Guid.NewGuid();

        (await client.GetAsync(PlanUri(examId), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PutAsJsonAsync(DateUri(examId), new UpdateExamDateRequest(Today), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.DeleteAsync(DateUri(examId), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StudyPlanEndpoints_UnknownExam_Return404ExamNotFound()
    {
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var examId = Guid.NewGuid();

        await (await client.GetAsync(PlanUri(examId), Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
        await (await client.PutAsJsonAsync(DateUri(examId), new UpdateExamDateRequest(Today), Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
        await (await client.DeleteAsync(DateUri(examId), Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task StudyPlanEndpoints_InactiveExam_Return404ExamNotFound()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        await (await client.GetAsync(PlanUri(content.InactiveExam.Id), Ct)).ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    // ---- PUT / DELETE exam date ----

    [Fact]
    public async Task PutExamDate_ThenPutAgainThenDelete_SavesChangesAndRemovesTheDate()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var first = await PutDateAsync(client, content.Exam.Id, Today.AddDays(30));
        first.ExamDate.ShouldBe(Today.AddDays(30));
        first.DaysLeft.ShouldBe(30);
        (await GetPlanAsync(client, content.Exam.Id)).ExamDate.ShouldBe(Today.AddDays(30));

        var second = await PutDateAsync(client, content.Exam.Id, Today.AddDays(60));
        second.ExamDate.ShouldBe(Today.AddDays(60));
        second.DaysLeft.ShouldBe(60);

        var delete = await client.DeleteAsync(DateUri(content.Exam.Id), Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var plan = await GetPlanAsync(client, content.Exam.Id);
        plan.ExamDate.ShouldBeNull();
        plan.DaysLeft.ShouldBeNull();
        plan.SuggestedDailyGoal.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteExamDate_WithoutDate_ReturnsNoContent()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var response = await client.DeleteAsync(DateUri(content.Exam.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1096)]
    public async Task PutExamDate_OutOfRange_Returns400WithDateKey(int daysFromToday)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var response = await client.PutAsJsonAsync(DateUri(content.Exam.Id), new UpdateExamDateRequest(Today.AddDays(daysFromToday)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationBody>(Ct);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe(["date"]);
        problem.Errors["date"].ShouldBe(["La fecha del examen debe estar entre hoy y dentro de 3 años."]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1095)]
    public async Task PutExamDate_AtTheLimits_Returns200(int daysFromToday)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var plan = await PutDateAsync(client, content.Exam.Id, Today.AddDays(daysFromToday));

        plan.DaysLeft.ShouldBe(daysFromToday);
    }

    [Fact]
    public async Task ExamDate_IsPerUserAndPerExam()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var alice = ApiFactory.CreateClientFor(host, NewUid());
        using var bob = ApiFactory.CreateClientFor(host, NewUid());

        await PutDateAsync(alice, content.Exam.Id, Today.AddDays(30));

        (await GetPlanAsync(alice, content.Exam.Id)).ExamDate.ShouldBe(Today.AddDays(30));
        (await GetPlanAsync(bob, content.Exam.Id)).ExamDate.ShouldBeNull();
        (await GetPlanAsync(alice, content.OtherExam.Id)).ExamDate.ShouldBeNull();

        // Deleting the other user's date or another exam's date leaves Alice's untouched.
        (await bob.DeleteAsync(DateUri(content.Exam.Id), Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await alice.DeleteAsync(DateUri(content.OtherExam.Id), Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await GetPlanAsync(alice, content.Exam.Id)).ExamDate.ShouldBe(Today.AddDays(30));
    }

    [Fact]
    public async Task DeleteMe_WithExamDate_DeletesTheDate()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var me = await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        await PutDateAsync(client, content.Exam.Id, Today.AddDays(30));

        var response = await client.DeleteAsync(MeUri, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        (await db.ExamDates.CountAsync(d => d.UserId == me!.Id, Ct)).ShouldBe(0);
    }

    // ---- GET study plan ----

    [Fact]
    public async Task GetStudyPlan_NewUser_ReturnsNotStartedTopicsAndNoDate()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var plan = await GetPlanAsync(client, content.Exam.Id);

        plan.ExamId.ShouldBe(content.Exam.Id);
        plan.Today.ShouldBe(Today);
        plan.DailyGoal.ShouldBe(10);
        plan.ExamDate.ShouldBeNull();
        plan.DaysLeft.ShouldBeNull();
        plan.SuggestedDailyGoal.ShouldBeNull();
        plan.AvailableQuestionCount.ShouldBe(7);
        plan.SeenQuestionCount.ShouldBe(0);
        plan.PendingQuestionCount.ShouldBe(7);
        plan.CoveragePercent.ShouldBe(0);
        plan.ReadinessPercent.ShouldBe(0);
        plan.Readiness.ShouldBe("NotStarted");

        // The topic without active questions is left out; the rest are listed by number, not started.
        plan.Topics.Select(t => t.Number).ShouldBe([1, 2]);
        plan.Topics.ShouldAllBe(t => t.Readiness == "NotStarted" && t.SeenQuestionCount == 0 && t.CoveragePercent == 0);
        plan.Topics[0].AvailableQuestionCount.ShouldBe(4);
        plan.Topics[1].AvailableQuestionCount.ShouldBe(3);
    }

    [Fact]
    public async Task GetStudyPlan_WithDateAndPendingQuestions_ReturnsDaysLeftAndSuggestedGoal()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        // 7 pending questions in 3 days: ceil(7 / 3) = 3 a day.
        var plan = await PutDateAsync(client, content.Exam.Id, Today.AddDays(3));

        plan.DaysLeft.ShouldBe(3);
        plan.SuggestedDailyGoal.ShouldBe(3);
        plan.PendingQuestionCount.ShouldBe(7);
    }

    [Fact]
    public async Task GetStudyPlan_ExamToday_HasNoSuggestedGoal()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());

        var plan = await PutDateAsync(client, content.Exam.Id, Today);

        plan.DaysLeft.ShouldBe(0);
        plan.SuggestedDailyGoal.ShouldBeNull();
    }

    [Fact]
    public async Task GetStudyPlan_DatePassedWithTime_ReturnsNegativeDaysLeft()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var time = new FakeTimeProvider(Now);
        using var host = WithTime(time);
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        await PutDateAsync(client, content.Exam.Id, Today.AddDays(2));

        time.Advance(TimeSpan.FromDays(5));
        var plan = await GetPlanAsync(client, content.Exam.Id);

        plan.ExamDate.ShouldBe(Today.AddDays(2));
        plan.DaysLeft.ShouldBe(-3);
        plan.SuggestedDailyGoal.ShouldBeNull();
    }

    [Fact]
    public async Task GetStudyPlan_AllQuestionsSeen_SuggestsZero()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var me = await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        var all = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).Select(q => (q, true)).ToArray();
        await SeedAttemptAsync(me!.Id, content.Exam.Id, all);

        var plan = await PutDateAsync(client, content.Exam.Id, Today.AddDays(10));

        plan.PendingQuestionCount.ShouldBe(0);
        plan.SuggestedDailyGoal.ShouldBe(0);
        plan.CoveragePercent.ShouldBe(100);
        plan.ReadinessPercent.ShouldBe(100);
        plan.Readiness.ShouldBe("High");
    }

    [Fact]
    public async Task GetStudyPlan_WithAnswers_ComputesCoverageAndReadinessPerTopicAndOverall()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var host = WithTime(new FakeTimeProvider(Now));
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        using var other = ApiFactory.CreateClientFor(host, NewUid());
        var me = await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        var otherMe = await other.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        var t1 = content.ActiveQuestionsOf(content.Topic1).ToList();
        var t2 = content.ActiveQuestionsOf(content.Topic2).ToList();

        // Topic 1: 2 of 4 seen, one right and one wrong (also one repeated right answer in another quiz); topic 2 not started.
        await SeedAttemptAsync(me!.Id, content.Exam.Id, [(t1[0], true), (t1[1], false)]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, [(t1[0], true)]);
        // Another user's answers and an inactive question's answer do not count as seen for this user.
        await SeedAttemptAsync(otherMe!.Id, content.Exam.Id, [(t2[0], true), (t2[1], true), (t2[2], true)]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, [(content.InactiveQuestionOf(content.Topic1), true)]);

        var plan = await GetPlanAsync(client, content.Exam.Id);

        var topic1 = plan.Topics.Single(t => t.Number == 1);
        topic1.SeenQuestionCount.ShouldBe(2);
        topic1.CoveragePercent.ShouldBe(50);
        // Answers: right, wrong, right, plus the inactive one (right) = 3 of 4 correct; readiness = 100 * 0.5 * 0.75 = 37.5 -> 38.
        topic1.AnsweredCount.ShouldBe(4);
        topic1.CorrectCount.ShouldBe(3);
        topic1.ReadinessPercent.ShouldBe(38);
        topic1.Readiness.ShouldBe("Low");

        var topic2 = plan.Topics.Single(t => t.Number == 2);
        topic2.SeenQuestionCount.ShouldBe(0);
        topic2.Readiness.ShouldBe("NotStarted");

        plan.AvailableQuestionCount.ShouldBe(7);
        plan.SeenQuestionCount.ShouldBe(2);
        plan.PendingQuestionCount.ShouldBe(5);
        plan.CoveragePercent.ShouldBe(29);
        // Global: 100 * (2/7) * (3/4) = 21.4 -> 21 (totals of the exam, not the mean of the topics).
        plan.ReadinessPercent.ShouldBe(21);
        plan.Readiness.ShouldBe("Low");
    }

    // ---- Helpers ----

    private WebApplicationFactory<Program> WithTime(FakeTimeProvider time) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(time);
        }));

    private static async Task<StudyPlanResponse> GetPlanAsync(HttpClient client, Guid examId)
    {
        var plan = await client.GetFromJsonAsync<StudyPlanResponse>(PlanUri(examId), Ct);
        return plan ?? throw new InvalidOperationException("The study plan response was empty.");
    }

    private static async Task<StudyPlanResponse> PutDateAsync(HttpClient client, Guid examId, DateOnly date)
    {
        var response = await client.PutAsJsonAsync(DateUri(examId), new UpdateExamDateRequest(date), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var plan = await response.Content.ReadFromJsonAsync<StudyPlanResponse>(Ct);
        return plan ?? throw new InvalidOperationException("The study plan response was empty.");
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

    private sealed record ValidationBody(Dictionary<string, string[]>? Errors);
}
