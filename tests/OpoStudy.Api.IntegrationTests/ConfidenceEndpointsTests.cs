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

public sealed class ConfidenceEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);
    private static readonly Uri SyncUri = new("/api/v1/quizzes/sync", UriKind.Relative);
    private static readonly Uri MockExamsUri = new("/api/v1/mock-exams", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri AnswersUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}/answers", UriKind.Relative);

    private static Uri StatsUri(Guid examId) => new($"/api/v1/me/stats?examId={examId}", UriKind.Relative);

    // ---- Quiz answers ----

    [Theory]
    [InlineData("Sure", AnswerConfidence.Sure)]
    [InlineData("Unsure", AnswerConfidence.Unsure)]
    [InlineData("unsure", AnswerConfidence.Unsure)]
    [InlineData(null, null)]
    public async Task SubmitAnswer_WithConfidence_StoresIt(string? value, AnswerConfidence? expected)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateQuizAsync(client, content);
        var question = content.Questions[quiz.Questions[0].QuestionId];

        var response = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id, value), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetConfidenceAsync(quiz.Id, question.Id)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("Maybe")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("Sure,Unsure")]
    public async Task SubmitAnswer_WithInvalidConfidence_Returns400AndDoesNotRecord(string value)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateQuizAsync(client, content);
        var question = content.Questions[quiz.Questions[0].QuestionId];

        var response = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id, value), Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors["confidence"].ShouldBe(["La confianza debe ser «Sure» o «Unsure»."]);
        var again = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.Id, question.CorrectOption.Id), Ct);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // ---- Sync ----

    [Fact]
    public async Task SyncQuiz_WithConfidence_StoresItWithTheAnswer()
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
                new SyncAnswerRequest(questions[0].Id, questions[0].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-5), "Unsure"),
                new SyncAnswerRequest(questions[1].Id, questions[1].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-4)),
            ]);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetConfidenceAsync(id, questions[0].Id)).ShouldBe(AnswerConfidence.Unsure);
        (await GetConfidenceAsync(id, questions[1].Id)).ShouldBeNull();
    }

    [Fact]
    public async Task SyncQuiz_WithInvalidConfidence_Returns400()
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
            [new SyncAnswerRequest(questions[0].Id, questions[0].CorrectOption.Id, DateTimeOffset.UtcNow.AddMinutes(-5), "x")]);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors.ContainsKey("confidence").ShouldBeTrue();
    }

    // ---- Mock exam ----

    [Fact]
    public async Task SubmitMockExam_WithUnsureAnswers_ReturnsRiskEffectAndCounts()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest(
        [
            new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id, "Unsure"),
            new MockExamAnswer(q[1].QuestionId, WrongOption(content, q[1].QuestionId), "Unsure"),
            new MockExamAnswer(q[2].QuestionId, content.Questions[q[2].QuestionId].CorrectOption.Id, "Sure"),
        ]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<SubmitMockExamResponse>(Ct)).ShouldNotBeNull().Result;
        result.Score.ShouldBe(5m); // (2 - 0.5) * 10 / 3
        result.UnsureCorrectCount.ShouldBe(1);
        result.UnsureIncorrectCount.ShouldBe(1);
        result.RiskEffect.ShouldBe(1.67m); // 5.00 - (1 correct, 0 wrong) 3.33
        var stored = await client.GetFromJsonAsync<MockExamResultResponse>(new Uri($"/api/v1/mock-exams/{mockExam.Id}/result", UriKind.Relative), Ct);
        stored.ShouldNotBeNull().RiskEffect.ShouldBe(1.67m);
    }

    [Fact]
    public async Task SubmitMockExam_WithoutUnsureAnswers_ReturnsNullRiskEffect()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest(
        [
            new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id, "Sure"),
            new MockExamAnswer(q[1].QuestionId, WrongOption(content, q[1].QuestionId)),
        ]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        var result = (await response.Content.ReadFromJsonAsync<SubmitMockExamResponse>(Ct)).ShouldNotBeNull().Result;
        result.UnsureCorrectCount.ShouldBe(0);
        result.UnsureIncorrectCount.ShouldBe(0);
        result.RiskEffect.ShouldBeNull();
    }

    [Fact]
    public async Task SubmitMockExam_WithInvalidConfidence_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var q = mockExam.Questions;
        var request = new SubmitMockExamRequest([new MockExamAnswer(q[0].QuestionId, content.Questions[q[0].QuestionId].CorrectOption.Id, "nope")]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), request, Ct);

        var errors = await ReadValidationErrorsAsync(response);
        errors["confidence"].ShouldBe(["La confianza debe ser «Sure» o «Unsure»."]);
    }

    // ---- Official exam ----

    [Fact]
    public async Task SubmitOfficialExam_WithConfidence_StoresIt()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var start = await client.PostAsync(new Uri($"/api/v1/official-exams/{official.Exam.Id}/attempts", UriKind.Relative), null, Ct);
        var attempt = (await start.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct)).ShouldNotBeNull();
        var request = new SubmitMockExamRequest(
        [
            new MockExamAnswer(official.Id(1), official.CorrectOption(1), "Unsure"),
            new MockExamAnswer(official.Id(2), official.WrongOption(2)),
        ]);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/official-exam-attempts/{attempt.Id}/submission", UriKind.Relative), request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetConfidenceAsync(attempt.Id, official.Id(1))).ShouldBe(AnswerConfidence.Unsure);
        (await GetConfidenceAsync(attempt.Id, official.Id(2))).ShouldBeNull();
    }

    // ---- Stats ----

    [Fact]
    public async Task GetStats_WithConfidenceAnswers_ReturnsCountsAndBreakEven()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var me = await GetMeAsync(client);
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        // 3 sure (2 correct), 2 unsure (1 correct), 1 unmarked.
        await SeedAttemptAsync(
            me.Id,
            content.Exam.Id,
            [
                (questions[0], true, AnswerConfidence.Sure),
                (questions[1], true, AnswerConfidence.Sure),
                (questions[2], false, AnswerConfidence.Sure),
                (questions[3], true, AnswerConfidence.Unsure),
            ]);
        await SeedAttemptAsync(me.Id, content.Exam.Id, [(questions[0], false, AnswerConfidence.Unsure), (questions[1], true, null)]);

        var stats = await GetStatsAsync(client, content.Exam.Id);

        var confidence = stats.Confidence;
        confidence.SureAnsweredCount.ShouldBe(3);
        confidence.SureCorrectCount.ShouldBe(2);
        confidence.UnsureAnsweredCount.ShouldBe(2);
        confidence.UnsureCorrectCount.ShouldBe(1);
        confidence.PenaltyRatio.ShouldBe(0.5m);
        confidence.BreakEvenPercent.ShouldBe(33.3m);
        confidence.Advice.ShouldBe("NotEnoughData");
        confidence.NetPerTen.ShouldBeNull();
    }

    [Theory]
    [InlineData(8, "Answer", 20, 1.0)]
    [InlineData(3, "LeaveBlank", 20, -2.8)]
    public async Task GetStats_With20UnsureAnswers_ReturnsAdviceAndNetPerTen(int correct, string advice, int total, double expectedNet)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services, activeQuestionsInTopic1: 4);
        using var client = factory.CreateClientFor(NewUid());
        var me = await GetMeAsync(client);
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        for (var i = 0; i < total; i++)
        {
            await SeedAttemptAsync(me.Id, content.Exam.Id, [(question, i < correct, AnswerConfidence.Unsure)]);
        }

        var stats = await GetStatsAsync(client, content.Exam.Id);

        stats.Confidence.UnsureAnsweredCount.ShouldBe(total);
        stats.Confidence.Advice.ShouldBe(advice);
        stats.Confidence.NetPerTen.ShouldBe((decimal)expectedNet);
    }

    [Fact]
    public async Task GetStats_DoesNotCountConfidenceOfOtherUsers()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var other = factory.CreateClientFor(NewUid());
        var otherMe = await GetMeAsync(other);
        using var client = factory.CreateClientFor(NewUid());
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        await SeedAttemptAsync(otherMe.Id, content.Exam.Id, [(question, true, AnswerConfidence.Sure)]);

        var stats = await GetStatsAsync(client, content.Exam.Id);

        stats.Confidence.SureAnsweredCount.ShouldBe(0);
        stats.Confidence.UnsureAnsweredCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetStats_ExamWithoutExercises_ReturnsNullPenalty()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var stats = await GetStatsAsync(client, content.OtherExam.Id);

        stats.Confidence.PenaltyRatio.ShouldBeNull();
        stats.Confidence.BreakEvenPercent.ShouldBeNull();
        stats.Confidence.NetPerTen.ShouldBeNull();
        stats.Confidence.Advice.ShouldBe("NotEnoughData");
    }

    // ---- Helpers ----

    private static Guid WrongOption(SeededContent content, Guid questionId) =>
        content.Questions[questionId].Options.First(o => !o.IsCorrect).Id;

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

    private async Task<AnswerConfidence?> GetConfidenceAsync(Guid quizId, Guid questionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        var attempt = await db.QuizAttempts.AsNoTracking().FirstAsync(a => a.Id == quizId, Ct);
        return attempt.Answers.Single(a => a.QuestionId == questionId).Confidence;
    }

    private async Task SeedAttemptAsync(Guid userId, Guid examId, IReadOnlyList<(Question Question, bool Correct, AnswerConfidence? Confidence)> answers)
    {
        var attempt = QuizAttempt.Create(userId, examId, null, QuizMode.Random, [.. answers.Select(a => a.Question.Id)], Now);
        for (var i = 0; i < answers.Count; i++)
        {
            var (question, correct, confidence) = answers[i];
            attempt.Answer(question, question.Options.First(o => o.IsCorrect == correct).Id, Now.AddSeconds(i), confidence);
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(attempt);
        await db.SaveChangesAsync(Ct);
    }

    private sealed record ValidationBody(Dictionary<string, string[]>? Errors);
}