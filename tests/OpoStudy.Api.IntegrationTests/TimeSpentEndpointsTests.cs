using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Stats;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class TimeSpentEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);
    private static readonly Uri SyncUri = new("/api/v1/quizzes/sync", UriKind.Relative);
    private static readonly Uri MockExamsUri = new("/api/v1/mock-exams", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri AnswersUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}/answers", UriKind.Relative);

    private static Uri StatsUri(Guid examId) => new($"/api/v1/me/stats?examId={examId}", UriKind.Relative);

    // ---- Quiz answers ----

    [Theory]
    [InlineData(48_000, 48_000)]
    [InlineData(0, 0)]
    [InlineData(300_000, 300_000)]
    [InlineData(300_001, null)]
    [InlineData(null, null)]
    public async Task SubmitAnswer_WithTimeSpent_StoresItNormalized(int? sent, int? expected)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateQuizAsync(client, content);
        var question = content.Questions[quiz.Questions[0].QuestionId];

        var response = await client.PostAsJsonAsync(
            AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id, null, sent), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetTimeSpentAsync(quiz.Id, question.Id)).ShouldBe(expected);
    }

    [Fact]
    public async Task SubmitAnswer_WithNegativeTimeSpent_Returns400AndDoesNotRecord()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateQuizAsync(client, content);
        var question = content.Questions[quiz.Questions[0].QuestionId];

        var response = await client.PostAsJsonAsync(
            AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id, null, -1), Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors["timeSpentMs"].ShouldBe(["El tiempo de respuesta no puede ser negativo."]);
        var again = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id), Ct);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // ---- Sync ----

    [Fact]
    public async Task SyncQuiz_WithTimeSpent_StoresItWithTheAnswer()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        var id = Guid.CreateVersion7();
        var request = new SyncQuizRequest(
            id,
            content.Exam.Id,
            content.Topic1.Id,
            "ByTopic",
            DateTimeOffset.UtcNow.AddMinutes(-10),
            [.. questions.Select(q => q.Id)],
            [
                new SyncAnswerRequest(questions[0].Id, questions[0].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-5), null, 33_000),
                new SyncAnswerRequest(questions[1].Id, questions[1].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-4)),
            ]);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetTimeSpentAsync(id, questions[0].Id)).ShouldBe(33_000);
        (await GetTimeSpentAsync(id, questions[1].Id)).ShouldBeNull();
    }

    [Fact]
    public async Task SyncQuiz_WithNegativeTimeSpent_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        var request = new SyncQuizRequest(
            Guid.CreateVersion7(),
            content.Exam.Id,
            content.Topic1.Id,
            "ByTopic",
            DateTimeOffset.UtcNow.AddMinutes(-10),
            [.. questions.Select(q => q.Id)],
            [new SyncAnswerRequest(questions[0].Id, questions[0].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-5), null, -5)]);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors.ContainsKey("timeSpentMs").ShouldBeTrue();
    }

    // ---- Mock exam ----

    [Fact]
    public async Task SubmitMockExam_WithTimes_ReturnsThemInTheResult()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest(
        [
            new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id, null, 30_000),
            new MockExamAnswer(q[1].QuestionId, content.Questions[q[1].QuestionId].CorrectOption.Id, null, 90_500),
            new MockExamAnswer(q[2].QuestionId, content.Questions[q[2].QuestionId].CorrectOption.Id, null, 400_000),
        ]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await client.GetFromJsonAsync<MockExamResultResponse>(new Uri($"/api/v1/mock-exams/{mockExam.Id}/result", UriKind.Relative), Ct);
        result.ShouldNotBeNull();
        result.Items.Single(i => i.QuestionId == q[0].QuestionId).TimeSpentMs.ShouldBe(30_000);
        result.Items.Single(i => i.QuestionId == q[1].QuestionId).TimeSpentMs.ShouldBe(90_500);
        result.Items.Single(i => i.QuestionId == q[2].QuestionId).TimeSpentMs.ShouldBeNull(); // above the cap
        result.TimedAnswerCount.ShouldBe(2);
        result.AverageSeconds.ShouldBe(60.3m); // (30 + 90.5) / 2 = 60.25
        result.ExamSecondsPerQuestion.ShouldBe(200m); // 10 min / 3 questions
    }

    [Fact]
    public async Task SubmitMockExam_WithoutTimes_ReturnsNullAverage()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest([new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id)]);

        await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        var result = await client.GetFromJsonAsync<MockExamResultResponse>(new Uri($"/api/v1/mock-exams/{mockExam.Id}/result", UriKind.Relative), Ct);
        result.ShouldNotBeNull();
        result.TimedAnswerCount.ShouldBe(0);
        result.AverageSeconds.ShouldBeNull();
        result.ExamSecondsPerQuestion.ShouldBe(200m);
    }

    [Fact]
    public async Task SubmitMockExam_WithNegativeTime_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest([new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id, null, -10)]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors["timeSpentMs"].ShouldBe(["El tiempo de respuesta no puede ser negativo."]);
    }

    // ---- Official exam ----

    [Fact]
    public async Task SubmitOfficialExam_WithTimes_StoresThem()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var start = await client.PostAsync(new Uri($"/api/v1/official-exams/{official.Exam.Id}/attempts", UriKind.Relative), null, Ct);
        var attempt = (await start.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct)).ShouldNotBeNull();
        var request = new SubmitMockExamRequest(
        [
            new MockExamAnswer(official.Id(1), official.CorrectOption(1), null, 41_000),
            new MockExamAnswer(official.Id(2), official.WrongOption(2)),
        ]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/official-exam-attempts/{attempt.Id}/submission", UriKind.Relative), request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetTimeSpentAsync(attempt.Id, official.Id(1))).ShouldBe(41_000);
        (await GetTimeSpentAsync(attempt.Id, official.Id(2))).ShouldBeNull();
    }

    // ---- Stats ----

    [Fact]
    public async Task GetStats_WithTimedAnswers_ReturnsAverageAndPerTopicAverage()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var me = await GetMeAsync(client);
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        var now = DateTimeOffset.UtcNow;
        await SeedAttemptAsync(me.Id, content.Exam.Id, now, [(questions[0], 10_000), (questions[1], 20_000), (questions[2], null)]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, now, [(questions[0], 33_000)]);

        var stats = await GetStatsAsync(client, content.Exam.Id);

        stats.Pace.TimedAnswerCount.ShouldBe(3);
        stats.Pace.AverageSeconds.ShouldBe(21m);
        var topic = stats.Quizzes.Topics.Single(t => t.TopicId == content.Topic1.Id);
        topic.AnsweredCount.ShouldBe(4);
        topic.AverageSeconds.ShouldBe(21m);
        stats.Pace.ExamSecondsPerQuestion.ShouldBe(200m);
        stats.Pace.ExamQuestionCount.ShouldBe(3);
        stats.Pace.ExamDurationMinutes.ShouldBe(10);
    }

    [Fact]
    public async Task GetStats_WithoutTimedAnswers_ReturnsNullAverages()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var me = await GetMeAsync(client);
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        await SeedAttemptAsync(me.Id, content.Exam.Id, DateTimeOffset.UtcNow, [(question, null)]);

        var stats = await GetStatsAsync(client, content.Exam.Id);

        stats.Pace.TimedAnswerCount.ShouldBe(0);
        stats.Pace.AverageSeconds.ShouldBeNull();
        stats.Quizzes.Topics.Single(t => t.TopicId == content.Topic1.Id).AverageSeconds.ShouldBeNull();
        stats.Pace.Weeks.ShouldAllBe(w => w.TimedAnswerCount == 0 && w.AverageSeconds == null);
    }

    [Fact]
    public async Task GetStats_Weeks_AreEightOldestFirstAndGroupAnswersByWeek()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var me = await GetMeAsync(client);
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        var now = DateTimeOffset.UtcNow;
        await SeedAttemptAsync(me.Id, content.Exam.Id, now, [(questions[0], 10_000), (questions[1], 30_000)]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, now.AddDays(-14), [(questions[0], 50_000)]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, now.AddDays(-80), [(questions[0], 99_000)]); // older than 8 weeks

        var stats = await GetStatsAsync(client, content.Exam.Id);

        var weeks = stats.Pace.Weeks;
        weeks.Count.ShouldBe(8);
        weeks.Select(w => w.WeekStart).ShouldBe([.. weeks.Select(w => w.WeekStart).Order()]);
        weeks.ShouldAllBe(w => w.WeekStart.DayOfWeek == DayOfWeek.Monday);
        weeks[7].TimedAnswerCount.ShouldBe(2);
        weeks[7].AverageSeconds.ShouldBe(20m);
        weeks[6].TimedAnswerCount.ShouldBe(0);
        weeks[6].AverageSeconds.ShouldBeNull();
        weeks[5].TimedAnswerCount.ShouldBe(1);
        weeks[5].AverageSeconds.ShouldBe(50m);
        stats.Pace.TimedAnswerCount.ShouldBe(4); // the total is not limited to 8 weeks
    }

    [Fact]
    public async Task GetStats_DoesNotCountTimesOfOtherUsers()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var other = factory.CreateClientFor(NewUid());
        var otherMe = await GetMeAsync(other);
        using var client = factory.CreateClientFor(NewUid());
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        await SeedAttemptAsync(otherMe.Id, content.Exam.Id, DateTimeOffset.UtcNow, [(question, 10_000)]);

        var stats = await GetStatsAsync(client, content.Exam.Id);

        stats.Pace.TimedAnswerCount.ShouldBe(0);
        stats.Pace.AverageSeconds.ShouldBeNull();
    }

    [Fact]
    public async Task GetStats_ExamWithoutExercises_ReturnsNullExamPace()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var stats = await GetStatsAsync(client, content.OtherExam.Id);

        stats.Pace.ExamSecondsPerQuestion.ShouldBeNull();
        stats.Pace.ExamQuestionCount.ShouldBeNull();
        stats.Pace.ExamDurationMinutes.ShouldBeNull();
        stats.Pace.Weeks.Count.ShouldBe(8);
    }

    // ---- Helpers ----

    private static async Task<QuizResponse> CreateQuizAsync(HttpClient client, SeededContent content)
    {
        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 3), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct)).ShouldNotBeNull();
    }

    private static async Task<MockExamResponse> CreateMockExamAsync(HttpClient client, Guid examId)
    {
        var response = await client.PostAsJsonAsync(MockExamsUri, new CreateMockExamRequest(examId, 1, null), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<MockExamResponse>(Ct)).ShouldNotBeNull();
    }

    private static async Task<UserProfileResponse> GetMeAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct)).ShouldNotBeNull();

    private static async Task<StatsResponse> GetStatsAsync(HttpClient client, Guid examId) =>
        (await client.GetFromJsonAsync<StatsResponse>(StatsUri(examId), Ct)).ShouldNotBeNull();

    private static async Task<Dictionary<string, string[]>> ReadValidationErrorsAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationBody>(Ct);
        return problem.ShouldNotBeNull().Errors.ShouldNotBeNull();
    }

    private async Task<int?> GetTimeSpentAsync(Guid quizId, Guid questionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        var attempt = await db.QuizAttempts.AsNoTracking().FirstAsync(a => a.Id == quizId, Ct);
        return attempt.Answers.Single(a => a.QuestionId == questionId).TimeSpentMs;
    }

    private async Task SeedAttemptAsync(Guid userId, Guid examId, DateTimeOffset at, IReadOnlyList<(Question Question, int? TimeSpentMs)> answers)
    {
        var attempt = QuizAttempt.Create(userId, examId, null, QuizMode.Random, [.. answers.Select(a => a.Question.Id)], at);
        for (var i = 0; i < answers.Count; i++)
        {
            var (question, timeSpentMs) = answers[i];
            attempt.Answer(question, question.CorrectOption.Id, at, timeSpentMs: timeSpentMs);
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(attempt);
        await db.SaveChangesAsync(Ct);
    }

    private sealed record ValidationBody(Dictionary<string, string[]>? Errors);
}
