using System.Net;
using System.Net.Http.Json;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.OfficialExams;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

/// <summary>Questions flagged as under review (spec 0062): the date reaches the app and mock exams avoid them.</summary>
public sealed class SourceChangeEndpointsTests(ApiFactory factory)
{
    private static readonly DateOnly ChangedOn = new(2026, 12, 1);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri QuizzesUri => new("/api/v1/quizzes", UriKind.Relative);

    private static Uri MockExamsUri => new("/api/v1/mock-exams", UriKind.Relative);

    private static async Task<MockExamResponse> CreateMockExamAsync(HttpClient client, Guid examId)
    {
        var response = await client.PostAsJsonAsync(MockExamsUri, new CreateMockExamRequest(examId, 1, null), Ct);
        return (await response.Content.ReadFromJsonAsync<MockExamResponse>(Ct)).ShouldNotBeNull();
    }

    [Fact]
    public async Task CreateQuiz_WithFlaggedQuestion_ReturnsSourceChangedOnOnlyForIt()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var flagged = content.ActiveQuestionsOf(content.Topic2).First();
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, flagged.Id);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct)).ShouldNotBeNull();
        quiz.Questions.Single(q => q.QuestionId == flagged.Id).SourceChangedOn.ShouldBe(ChangedOn);
        quiz.Questions.Where(q => q.QuestionId != flagged.Id).ShouldAllBe(q => q.SourceChangedOn == null);

        // The notice is also there when the quiz is read again.
        var reread = await client.GetFromJsonAsync<QuizResponse>(new Uri($"/api/v1/quizzes/{quiz.Id}", UriKind.Relative), Ct);
        reread.ShouldNotBeNull().Questions.Single(q => q.QuestionId == flagged.Id).SourceChangedOn.ShouldBe(ChangedOn);
    }

    [Fact]
    public async Task GetOfflineContent_WithFlaggedQuestion_ReturnsSourceChangedOnOnlyForIt()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var flagged = content.ActiveQuestionsOf(content.Topic1).First();
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, flagged.Id);
        using var client = factory.CreateClientFor(NewUid());

        var body = await client.GetFromJsonAsync<OfflineContentResponse>(new Uri($"/api/v1/exams/{content.Exam.Id}/offline-content", UriKind.Relative), Ct);

        var questions = body.ShouldNotBeNull().Topics.SelectMany(t => t.Questions).ToList();
        questions.Single(q => q.Id == flagged.Id).SourceChangedOn.ShouldBe(ChangedOn);
        questions.Count(q => q.SourceChangedOn is not null).ShouldBe(1);
    }

    [Fact]
    public async Task CreateMockExam_WithEnoughUnflaggedQuestions_ExcludesFlaggedOnes()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var flagged = content.ActiveQuestionsOf(content.Topic1).First();
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, flagged.Id);
        using var client = factory.CreateClientFor(NewUid());

        // Exercise 1 draws 3 of the 4 active questions of Block I: the three unflagged ones, always.
        for (var i = 0; i < 3; i++)
        {
            var mockExam = await CreateMockExamAsync(client, content.Exam.Id);

            mockExam.Questions.Count.ShouldBe(3);
            mockExam.Questions.Select(q => q.QuestionId).ShouldNotContain(flagged.Id);
        }
    }

    [Fact]
    public async Task CreateMockExam_WithTooFewUnflaggedQuestions_CompletesWithFlaggedOnes()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var active = content.ActiveQuestionsOf(content.Topic1).ToList();
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, active[0].Id, active[1].Id);
        using var client = factory.CreateClientFor(NewUid());

        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);

        var ids = mockExam.Questions.Select(q => q.QuestionId).ToList();
        ids.Count.ShouldBe(3);
        ids.ShouldContain(active[2].Id);
        ids.ShouldContain(active[3].Id);
        ids.Count(id => id == active[0].Id || id == active[1].Id).ShouldBe(1);
    }

    [Fact]
    public async Task SubmitMockExam_WithFlaggedQuestion_ReturnsSourceChangedOnInResult()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var mockExam = await CreateMockExamAsync(client, content.Exam.Id);
        var flaggedId = mockExam.Questions[0].QuestionId;
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, flaggedId);

        var response = await client.PostAsJsonAsync(new Uri($"/api/v1/mock-exams/{mockExam.Id}/submission", UriKind.Relative), new SubmitMockExamRequest([]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<SubmitMockExamResponse>(Ct)).ShouldNotBeNull().Result;
        result.Items.Single(i => i.QuestionId == flaggedId).SourceChangedOn.ShouldBe(ChangedOn);
        result.Items.Count(i => i.SourceChangedOn is not null).ShouldBe(1);
    }

    [Fact]
    public async Task SubmitOfficialExam_WithFlaggedQuestion_ReturnsSourceChangedOnInResult()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        await ContentSeeder.MarkSourceChangedAsync(factory.Services, ChangedOn, official.Id(2));
        using var client = factory.CreateClientFor(NewUid());
        var start = await client.PostAsync(new Uri($"/api/v1/official-exams/{official.Exam.Id}/attempts", UriKind.Relative), null, Ct);
        var attempt = (await start.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct)).ShouldNotBeNull();

        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/official-exam-attempts/{attempt.Id}/submission", UriKind.Relative),
            new SubmitMockExamRequest([new MockExamAnswer(official.Id(1), official.CorrectOption(1))]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<SubmitOfficialExamResponse>(Ct)).ShouldNotBeNull().Result;
        result.Items.Single(i => i.Number == 2).SourceChangedOn.ShouldBe(ChangedOn);
        result.Items.Count(i => i.SourceChangedOn is not null).ShouldBe(1);
    }
}
