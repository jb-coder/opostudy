using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class QuizRetakeEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri QuizUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}", UriKind.Relative);

    private static Uri AnswersUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}/answers", UriKind.Relative);

    private static Uri RetakeUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}/retake", UriKind.Relative);

    private static async Task<QuizResponse> CreateQuizAsync(HttpClient client, Guid examId, Guid? topicId, int count)
    {
        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(examId, topicId, count), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct))!;
    }

    private static async Task AnswerAsync(HttpClient client, QuizResponse quiz, QuizQuestionResponse question, SeededContent content)
    {
        var option = content.Questions[question.QuestionId].CorrectOption.Id;
        var response = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.QuestionId, option), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task DeactivateAsync(params Guid[] questionIds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        foreach (var question in await db.Questions.Where(q => questionIds.Contains(q.Id)).ToListAsync(Ct))
        {
            question.Deactivate();
        }

        await db.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task RetakeQuiz_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsync(RetakeUri(Guid.NewGuid()), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RetakeQuiz_OwnFinishedQuiz_CreatesRetakeWithSameQuestions()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(client, content.Exam.Id, content.Topic1.Id, 4);
        foreach (var question in original.Questions)
        {
            await AnswerAsync(client, original, question, content);
        }

        var response = await client.PostAsync(RetakeUri(original.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var retake = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        retake.ShouldNotBeNull();
        response.Headers.Location?.ToString().ShouldBe($"/api/v1/quizzes/{retake.Id}");
        retake.Id.ShouldNotBe(original.Id);
        retake.Mode.ShouldBe("Retake");
        retake.ExamId.ShouldBe(original.ExamId);
        retake.TopicId.ShouldBe(content.Topic1.Id);
        retake.FinishedAt.ShouldBeNull();
        retake.Questions.Select(q => q.QuestionId).ShouldBe(original.Questions.Select(q => q.QuestionId), ignoreOrder: true);
        retake.Questions.Select(q => q.Order).ShouldBe([0, 1, 2, 3]);
        retake.Questions.ShouldAllBe(q => q.Feedback == null);
    }

    [Fact]
    public async Task RetakeQuiz_OwnQuiz_LeavesOriginalUnchanged()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(client, content.Exam.Id, content.Topic1.Id, 4);
        foreach (var question in original.Questions)
        {
            await AnswerAsync(client, original, question, content);
        }

        var before = await client.GetFromJsonAsync<QuizResponse>(QuizUri(original.Id), Ct);
        before.ShouldNotBeNull();
        before.FinishedAt.ShouldNotBeNull();

        (await client.PostAsync(RetakeUri(original.Id), null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var after = await client.GetFromJsonAsync<QuizResponse>(QuizUri(original.Id), Ct);
        after.ShouldNotBeNull();
        after.Mode.ShouldBe(before.Mode);
        after.FinishedAt.ShouldBe(before.FinishedAt);
        after.CorrectCount.ShouldBe(before.CorrectCount);
        after.IncorrectCount.ShouldBe(before.IncorrectCount);
        after.Questions.Select(q => (q.QuestionId, q.Order, q.Feedback?.IsCorrect))
            .ShouldBe(before.Questions.Select(q => (q.QuestionId, q.Order, q.Feedback?.IsCorrect)));
    }

    [Fact]
    public async Task RetakeQuiz_DeactivatedQuestion_IsSkipped()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(client, content.Exam.Id, content.Topic1.Id, 4);
        var deactivated = original.Questions[1].QuestionId;
        await DeactivateAsync(deactivated);

        var response = await client.PostAsync(RetakeUri(original.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var retake = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        retake.ShouldNotBeNull();
        retake.Questions.Count.ShouldBe(3);
        retake.Questions.Select(q => q.QuestionId).ShouldNotContain(deactivated);
    }

    [Fact]
    public async Task RetakeQuiz_AllQuestionsDeactivated_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(client, content.Exam.Id, content.Topic1.Id, 4);
        await DeactivateAsync([.. original.Questions.Select(q => q.QuestionId)]);

        var response = await client.PostAsync(RetakeUri(original.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_questions_available");
    }

    [Fact]
    public async Task RetakeQuiz_OtherUsersQuiz_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var owner = factory.CreateClientFor(NewUid());
        using var other = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(owner, content.Exam.Id, content.Topic1.Id, 4);

        var response = await other.PostAsync(RetakeUri(original.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "quiz.not_found");
    }

    [Fact]
    public async Task RetakeQuiz_UnknownQuiz_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(RetakeUri(Guid.NewGuid()), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "quiz.not_found");
    }

    [Fact]
    public async Task RetakeQuiz_MockExam_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var created = await client.PostAsJsonAsync(
            new Uri("/api/v1/mock-exams", UriKind.Relative), new CreateMockExamRequest(content.Exam.Id, 1, null), Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var mockExam = await created.Content.ReadFromJsonAsync<MockExamResponse>(Ct);
        mockExam.ShouldNotBeNull();

        var response = await client.PostAsync(RetakeUri(mockExam.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.retake_not_allowed");
    }

    [Fact]
    public async Task RetakeQuiz_OfficialExam_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var started = await client.PostAsync(
            new Uri($"/api/v1/official-exams/{official.Exam.Id}/attempts", UriKind.Relative), null, Ct);
        started.StatusCode.ShouldBe(HttpStatusCode.Created);
        var attempt = await started.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct);
        attempt.ShouldNotBeNull();

        var response = await client.PostAsync(RetakeUri(attempt.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.retake_not_allowed");
    }

    [Fact]
    public async Task RetakeQuiz_PracticalCase_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var testCase = await ContentSeeder.SeedTestCaseAsync(factory.Services, content, 5);
        using var client = factory.CreateClientFor(NewUid());
        var created = await client.PostAsync(new Uri($"/api/v1/practical-cases/{testCase.Case.Id}/quizzes", UriKind.Relative), null, Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = await created.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        quiz.ShouldNotBeNull();

        var response = await client.PostAsync(RetakeUri(quiz.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.retake_not_allowed");
    }

    [Fact]
    public async Task RetakeQuiz_OfARetake_CreatesAnotherRetake()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var original = await CreateQuizAsync(client, content.Exam.Id, null, 3);
        var first = await (await client.PostAsync(RetakeUri(original.Id), null, Ct)).Content.ReadFromJsonAsync<QuizResponse>(Ct);
        first.ShouldNotBeNull();

        var response = await client.PostAsync(RetakeUri(first.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var second = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        second.ShouldNotBeNull();
        second.Mode.ShouldBe("Retake");
        second.TopicId.ShouldBeNull();
        second.Questions.Select(q => q.QuestionId).ShouldBe(original.Questions.Select(q => q.QuestionId), ignoreOrder: true);
    }
}