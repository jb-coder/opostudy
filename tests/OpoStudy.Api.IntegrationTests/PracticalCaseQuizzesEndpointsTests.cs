using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Gradings;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Stats;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

/// <summary>Practical cases of test format: the quiz of a case and its exclusion from everything that works by topic (spec 0038).</summary>
public sealed class PracticalCaseQuizzesEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri CaseQuizzesUri(Guid caseId) => new($"/api/v1/practical-cases/{caseId}/quizzes", UriKind.Relative);

    private static Uri QuizUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}", UriKind.Relative);

    private static Uri AnswersUri(Guid quizId) => new($"/api/v1/quizzes/{quizId}/answers", UriKind.Relative);

    private static async Task<(SeededContent Content, SeededTestCase TestCase)> SeedAsync(ApiFactory factory, int questionCount = 5)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var testCase = await ContentSeeder.SeedTestCaseAsync(factory.Services, content, questionCount);
        return (content, testCase);
    }

    private static async Task<QuizResponse> CreateCaseQuizAsync(HttpClient client, Guid caseId)
    {
        var response = await client.PostAsync(CaseQuizzesUri(caseId), null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct))!;
    }

    private static async Task<AnswerFeedbackResponse> AnswerAsync(HttpClient client, QuizResponse quiz, QuizQuestionResponse question, bool correct)
    {
        // Seeded questions have the option at order 1 as the correct one.
        var option = correct ? question.Options.Single(o => o.Order == 1) : question.Options.First(o => o.Order != 1);
        var response = await client.PostAsJsonAsync(AnswersUri(quiz.Id), new SubmitAnswerRequest(question.QuestionId, option.Id), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AnswerFeedbackResponse>(Ct))!;
    }

    // ---- Listing and detail ----

    [Fact]
    public async Task ListPracticalCases_WithATestCase_ReturnsFormatAndQuestionCount()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var cases = await client.GetFromJsonAsync<List<PracticalCaseSummaryResponse>>(new Uri($"/api/v1/exams/{content.Exam.Id}/practical-cases", UriKind.Relative), Ct);

        cases.ShouldNotBeNull();
        var item = cases.Single(c => c.Id == testCase.Case.Id);
        item.Format.ShouldBe("Test");
        item.QuestionCount.ShouldBe(5);
        item.PartCount.ShouldBe(0);
        item.MaxPoints.ShouldBe(0);
        cases.Where(c => c.Id != testCase.Case.Id).ShouldAllBe(c => c.Format == "Developed" && c.QuestionCount == 0);
    }

    [Fact]
    public async Task GetPracticalCase_TestCase_ReturnsNoPartsAndTheQuestionCount()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var practicalCase = await client.GetFromJsonAsync<PracticalCaseResponse>(new Uri($"/api/v1/practical-cases/{testCase.Case.Id}", UriKind.Relative), Ct);

        practicalCase.ShouldNotBeNull();
        practicalCase.Format.ShouldBe("Test");
        practicalCase.QuestionCount.ShouldBe(5);
        practicalCase.Parts.ShouldBeEmpty();
        practicalCase.Statement.ShouldBe("COMMON-STATEMENT of the test case");
    }

    // ---- POST /practical-cases/{id}/quizzes ----

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsync(CaseQuizzesUri(Guid.NewGuid()), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithActiveQuestions_ReturnsThemInKeyOrderWithTheStatement()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(CaseQuizzesUri(testCase.Case.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        quiz.ShouldNotBeNull();
        response.Headers.Location?.ToString().ShouldBe($"/api/v1/quizzes/{quiz.Id}");
        quiz.Mode.ShouldBe("PracticalCase");
        quiz.ExamId.ShouldBe(content.Exam.Id);
        quiz.TopicId.ShouldBeNull();
        quiz.PracticalCase.ShouldBe(new QuizPracticalCaseResponse(testCase.Case.Id, "Test case", "COMMON-STATEMENT of the test case", 25));
        quiz.Questions.Select(q => q.QuestionId).ShouldBe(testCase.Questions.Select(q => q.Id));
        quiz.Questions.Select(q => q.Order).ShouldBe([0, 1, 2, 3, 4]);
        quiz.Questions.ShouldAllBe(q => q.Feedback == null && !q.IsBookmarked && q.Options.Count == 4);
        quiz.Questions.Select(q => q.QuestionId).ShouldNotContain(testCase.InactiveQuestion.Id);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldNotContain("Case explanation");
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_Twice_CreatesTwoQuizzes()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var first = await CreateCaseQuizAsync(client, testCase.Case.Id);
        var second = await CreateCaseQuizAsync(client, testCase.Case.Id);

        second.Id.ShouldNotBe(first.Id);
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithUnknownCase_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(CaseQuizzesUri(Guid.NewGuid()), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "practical_case.not_found");
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithInactiveCase_Returns404()
    {
        var (_, testCase) = await SeedAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            (await db.PracticalCases.SingleAsync(c => c.Id == testCase.Case.Id, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(CaseQuizzesUri(testCase.Case.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "practical_case.not_found");
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithDevelopedCase_Returns422NotTest()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(CaseQuizzesUri(content.PracticalCases.CaseA.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "practical_case.not_test");
    }

    [Fact]
    public async Task CreatePracticalCaseQuiz_WithoutActiveQuestions_Returns422NoQuestions()
    {
        var (_, testCase) = await SeedAsync(factory, questionCount: 0);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(CaseQuizzesUri(testCase.Case.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "practical_case.no_questions");
    }

    // ---- Answering ----

    [Fact]
    public async Task SubmitAnswer_InAPracticalCaseQuiz_GivesFeedbackXpAndNoReviewSchedule()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);

        var right = await AnswerAsync(client, quiz, quiz.Questions[0], correct: true);
        var wrong = await AnswerAsync(client, quiz, quiz.Questions[1], correct: false);

        right.Feedback.IsCorrect.ShouldBeTrue();
        right.Feedback.Explanation.ShouldBe("Case explanation 1");
        right.Xp.Gained.ShouldBeGreaterThan(0);
        right.DailyProgress.AnsweredToday.ShouldBeGreaterThan(0);
        wrong.Feedback.IsCorrect.ShouldBeFalse();
        wrong.CorrectCount.ShouldBe(1);
        wrong.IncorrectCount.ShouldBe(1);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        var ids = testCase.Questions.Select(q => q.Id).ToList();
        (await db.ReviewSchedules.CountAsync(r => ids.Contains(r.QuestionId), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task SubmitAnswer_LastQuestion_FinishesTheQuiz()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);

        AnswerFeedbackResponse? last = null;
        foreach (var question in quiz.Questions)
        {
            last = await AnswerAsync(client, quiz, question, correct: true);
        }

        last.ShouldNotBeNull();
        last.QuizFinished.ShouldBeTrue();
        var reloaded = await client.GetFromJsonAsync<QuizResponse>(QuizUri(quiz.Id), Ct);
        reloaded.ShouldNotBeNull();
        reloaded.FinishedAt.ShouldNotBeNull();
        reloaded.PracticalCase!.Statement.ShouldBe("COMMON-STATEMENT of the test case");
        reloaded.PracticalCase.EstimatedMinutes.ShouldBe(25);
        reloaded.Questions.ShouldAllBe(q => q.Feedback != null);
    }

    // ---- History and resuming ----

    [Fact]
    public async Task ListQuizzes_WithAPracticalCaseQuiz_ReturnsItsTitle()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);

        var list = await client.GetFromJsonAsync<List<QuizSummaryResponse>>(new Uri("/api/v1/quizzes?skip=0&take=5", UriKind.Relative), Ct);

        var summary = list.ShouldNotBeNull().ShouldHaveSingleItem();
        summary.Id.ShouldBe(quiz.Id);
        summary.Mode.ShouldBe("PracticalCase");
        summary.TopicTitle.ShouldBeNull();
        summary.PracticalCaseTitle.ShouldBe("Test case");
        summary.QuestionCount.ShouldBe(5);
    }

    [Fact]
    public async Task GetQuiz_OfAnotherUser_Returns404()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var owner = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(owner, testCase.Case.Id);
        using var other = factory.CreateClientFor(NewUid());

        var response = await other.GetAsync(QuizUri(quiz.Id), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "quiz.not_found");
    }

    // ---- Gradings, bookmarks and reports ----

    [Fact]
    public async Task SubmitGrading_OfATestCase_Returns422NotGradable()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/practical-cases/{testCase.Case.Id}/gradings", UriKind.Relative), new SubmitGradingRequest(["a"]), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "practical_case.not_gradable");
    }

    [Fact]
    public async Task Bookmark_PracticalCaseQuestion_Returns404()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PutAsync(new Uri($"/api/v1/questions/{testCase.Questions[0].Id}/bookmark", UriKind.Relative), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
    }

    [Fact]
    public async Task Report_PracticalCaseQuestion_Returns204()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/questions/{testCase.Questions[0].Id}/reports", UriKind.Relative),
            new CreateQuestionReportRequest("Typo", null),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Report_InactivePracticalCaseQuestion_Returns404()
    {
        var (_, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/questions/{testCase.InactiveQuestion.Id}/reports", UriKind.Relative),
            new CreateQuestionReportRequest("Typo", null),
            Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
    }

    [Fact]
    public async Task SyncQuiz_WithPracticalCaseMode_IsRejected()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            new Uri("/api/v1/quizzes/sync", UriKind.Relative),
            new SyncQuizRequest(Guid.NewGuid(), content.Exam.Id, null, "PracticalCase", DateTimeOffset.UtcNow, [testCase.Questions[0].Id], []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---- Exclusion from everything that works by topic ----

    [Fact]
    public async Task RandomQuiz_WithATestCaseInTheExam_NeverIncludesItsQuestions()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 100), Ct);

        var quiz = await response.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        quiz.ShouldNotBeNull();
        var caseIds = testCase.Questions.Select(q => q.Id).ToHashSet();
        quiz.Questions.Select(q => q.QuestionId).ShouldNotContain(id => caseIds.Contains(id));
        quiz.Questions.Count.ShouldBe(7);
    }

[Fact]
    public async Task ListTopics_WithATestCaseInTheExam_CountsOnlyTopicQuestions()
    {
        var (content, _) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var topics = await client.GetFromJsonAsync<List<TopicResponse>>(new Uri($"/api/v1/exams/{content.Exam.Id}/topics", UriKind.Relative), Ct);

        topics.ShouldNotBeNull();
        topics.Sum(t => t.QuestionCount).ShouldBe(7);
    }

    [Fact]
    public async Task OfflineContent_WithATestCaseInTheExam_DoesNotIncludeItsQuestions()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var offline = await client.GetFromJsonAsync<OfflineContentResponse>(new Uri($"/api/v1/exams/{content.Exam.Id}/offline-content", UriKind.Relative), Ct);

        offline.ShouldNotBeNull();
        var ids = offline.Topics.SelectMany(t => t.Questions).Select(q => q.Id).ToHashSet();
        ids.Count.ShouldBe(7);
        ids.ShouldNotContain(id => testCase.Questions.Any(q => q.Id == id));
    }

    [Fact]
    public async Task Mistakes_AfterAWrongAnswerInAPracticalCaseQuiz_AreEmpty()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);
        await AnswerAsync(client, quiz, quiz.Questions[0], correct: false);

        var summary = await client.GetFromJsonAsync<MistakeSummaryResponse>(new Uri($"/api/v1/exams/{content.Exam.Id}/mistakes", UriKind.Relative), Ct);
        var review = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, MistakesOnly: true), Ct);

        summary.ShouldNotBeNull();
        summary.Total.ShouldBe(0);
        summary.Topics.ShouldBeEmpty();
        await review.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_mistakes");
    }

    [Fact]
    public async Task SpacedReview_AfterAnsweringAPracticalCaseQuiz_HasNothingDue()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);
        await AnswerAsync(client, quiz, quiz.Questions[0], correct: false);

        var review = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, DueOnly: true), Ct);

        await review.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_due_reviews");
    }

    [Fact]
    public async Task Stats_AfterAnsweringAPracticalCaseQuiz_HaveNoTopicAnswers()
    {
        var (content, testCase) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());
        var quiz = await CreateCaseQuizAsync(client, testCase.Case.Id);
        await AnswerAsync(client, quiz, quiz.Questions[0], correct: true);

        var stats = await client.GetFromJsonAsync<StatsResponse>(new Uri($"/api/v1/me/stats?examId={content.Exam.Id}", UriKind.Relative), Ct);

        stats.ShouldNotBeNull();
        stats.Quizzes.Topics.ShouldBeEmpty();
        stats.Quizzes.AnsweredCount.ShouldBe(0);
        stats.Quizzes.CorrectCount.ShouldBe(0);
    }

    [Fact]
    public async Task CreateMockExam_WithATestCaseInTheExam_DoesNotCountItsQuestionsAsCandidates()
    {
        // Exercise 2 needs 5 questions of "Block I" (4 available); the 5 questions of the test case must not fill the gap.
        var (content, _) = await SeedAsync(factory);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(new Uri("/api/v1/mock-exams", UriKind.Relative), new OpoStudy.Contracts.MockExams.CreateMockExamRequest(content.Exam.Id, 2, null), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "mock_exam.not_enough_questions");
    }
}