using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class QuestionSearchEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);
    private static readonly Uri SyncUri = new("/api/v1/quizzes/sync", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Uri SearchUri(Guid examId, string q) =>
        new($"/api/v1/exams/{examId}/questions/search?q={Uri.EscapeDataString(q)}", UriKind.Relative);

    // ---- Migration smoke ----

    [Fact]
    public async Task EsUnaccent_AccentedWordAndUnaccentedQuery_Match()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();

        var matches = await db.Database
            .SqlQuery<bool>($"SELECT to_tsvector('es_unaccent', 'Análisis') @@ websearch_to_tsquery('es_unaccent', 'analisis') AS \"Value\"")
            .SingleAsync(Ct);

        matches.ShouldBeTrue();
    }

    // ---- Matching ----

    [Theory]
    [InlineData("análisis del silencio", "ANALISIS")]
    [InlineData("el Silencio administrativo", "silencios")]
    [InlineData("los silencios administrativos", "SILENCIO")]
    [InlineData("Análisis de requisitos", "análisis")]
    public async Task Search_AccentsCaseAndPlurals_AreIgnored(string statement, string query)
    {
        var (exam, topic, client) = await StartAsync();
        var question = await AddQuestionAsync(topic, statement);

        var result = await SearchAsync(client, exam.Id, query);

        result.Results.Select(r => r.QuestionId).ShouldBe([question.Id]);
    }

    [Theory]
    [InlineData("statement")]
    [InlineData("option")]
    [InlineData("explanation")]
    [InlineData("note")]
    public async Task Search_WordInOneField_FindsTheQuestion(string field)
    {
        var (exam, topic, client) = await StartAsync();
        var word = $"zz{Guid.NewGuid():N}";
        var question = await AddQuestionAsync(
            topic,
            field == "statement" ? $"Statement with {word}?" : "Plain statement?",
            explanation: field == "explanation" ? $"Explained by {word}" : "Plain explanation",
            options: ["Plain A", field == "option" ? $"Option {word}" : "Plain B"]);
        await AddQuestionAsync(topic, "Other statement?");
        if (field == "note")
        {
            await SaveNoteAsync(client, question.Id, $"my {word} note");
        }

        var result = await SearchAsync(client, exam.Id, word);

        result.Results.Select(r => r.QuestionId).ShouldBe([question.Id]);
    }

    [Fact]
    public async Task Search_NoteOfAnotherUser_DoesNotMatch()
    {
        var (exam, topic, client) = await StartAsync();
        var word = $"zz{Guid.NewGuid():N}";
        var question = await AddQuestionAsync(topic, "Plain statement?");
        using var other = factory.CreateClientFor(NewUid());
        await SaveNoteAsync(other, question.Id, $"secret {word}");

        (await SearchAsync(client, exam.Id, word)).Results.ShouldBeEmpty();
        (await SearchAsync(other, exam.Id, word)).Results.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Search_QuestionsOutsideTheActiveTopicsOfTheExam_AreExcluded()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        await ContentSeeder.SeedTestCaseAsync(factory.Services, content);
        await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);

        var topicHits = await SearchAsync(client, content.Exam.Id, "statement");
        var caseHits = await SearchAsync(client, content.Exam.Id, "case question");
        var officialHits = await SearchAsync(client, content.Exam.Id, "official statement");

        var expected = content.Questions.Values
            .Where(q => q.IsActive && (q.TopicId == content.Topic1.Id || q.TopicId == content.Topic2.Id))
            .Select(q => q.Id);
        topicHits.Results.Select(r => r.QuestionId).Order().ShouldBe(expected.Order());
        caseHits.Results.ShouldBeEmpty();
        officialHits.Results.ShouldBeEmpty();
    }

    [Fact]
    public async Task Search_Results_ComeWithTopicOptionsByOrderAndTheCorrectOne()
    {
        var (exam, topic, client) = await StartAsync();
        var question = await AddQuestionAsync(topic, "Quién resuelve el recurso?", options: ["Uno", "Dos", "Tres", "Cuatro"], correctIndex: 2);

        var result = (await SearchAsync(client, exam.Id, "recurso")).Results.Single();

        result.QuestionId.ShouldBe(question.Id);
        result.TopicId.ShouldBe(topic.Id);
        result.TopicNumber.ShouldBe(topic.Number);
        result.TopicTitle.ShouldBe(topic.Title);
        result.Options.Select(o => o.Text).ShouldBe(["Uno", "Dos", "Tres", "Cuatro"]);
        result.Options.Select(o => o.IsCorrect).ShouldBe([false, false, true, false]);
        result.Explanation.ShouldBe(question.Explanation);
        result.LegalReference.ShouldBe(question.LegalReference);
    }

    [Fact]
    public async Task Search_StatementMatchAndExplanationOnlyMatch_StatementComesFirst()
    {
        var (exam, topic, client) = await StartAsync();
        var word = $"zz{Guid.NewGuid():N}";
        var onlyExplanation = await AddQuestionAsync(topic, "Plain statement?", explanation: $"About {word}");
        var inStatement = await AddQuestionAsync(topic, $"About {word}?");

        var result = await SearchAsync(client, exam.Id, word);

        result.Results.Select(r => r.QuestionId).ShouldBe([inStatement.Id, onlyExplanation.Id]);
    }

    [Fact]
    public async Task Search_MoreThanTheLimit_ReturnsTheLimitAndHasMore()
    {
        var (exam, topic, client) = await StartAsync();
        var word = $"zz{Guid.NewGuid():N}";
        await AddQuestionsAsync(topic, Limits.MaxSearchResults + 1, i => $"Many {word} {i}?");

        var result = await SearchAsync(client, exam.Id, word);

        result.Results.Count.ShouldBe(Limits.MaxSearchResults);
        result.HasMore.ShouldBeTrue();
    }

    [Fact]
    public async Task Search_ExactlyTheLimit_DoesNotHaveMore()
    {
        var (exam, topic, client) = await StartAsync();
        var word = $"zz{Guid.NewGuid():N}";
        await AddQuestionsAsync(topic, Limits.MaxSearchResults, i => $"Many {word} {i}?");

        var result = await SearchAsync(client, exam.Id, word);

        result.Results.Count.ShouldBe(Limits.MaxSearchResults);
        result.HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task Search_OnlyStopWords_ReturnsEmpty()
    {
        var (exam, topic, client) = await StartAsync();
        await AddQuestionAsync(topic, "La ley de la jungla?");

        var response = await client.GetAsync(SearchUri(exam.Id, "de la"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<QuestionSearchResponse>(Ct))!;
        body.Results.ShouldBeEmpty();
        body.HasMore.ShouldBeFalse();
    }

    // ---- Validation ----

    [Theory]
    [InlineData(1)]
    [InlineData(101)]
    public async Task Search_TextOutOfRange_Returns400(int length)
    {
        var (exam, _, client) = await StartAsync();

        var response = await client.GetAsync(SearchUri(exam.Id, new string('a', length)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Escribe entre 2 y 100 caracteres para buscar.");
    }

    [Fact]
    public async Task Search_MissingText_Returns400()
    {
        var (exam, _, client) = await StartAsync();

        var response = await client.GetAsync(new Uri($"/api/v1/exams/{exam.Id}/questions/search", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_UnknownExam_Returns404()
    {
        var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(SearchUri(Guid.NewGuid(), "silencio"), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task Search_InactiveExam_Returns404()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);

        var response = await client.GetAsync(SearchUri(content.InactiveExam.Id, "silencio"), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUri(Guid.NewGuid(), "silencio"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- QuestionIds ----

    [Fact]
    public async Task CreateQuiz_QuestionIds_CreatesSearchQuizWithOnlyValidQuestions()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var valid = content.ActiveQuestionsOf(content.Topic1).Take(2).Append(content.ActiveQuestionsOf(content.Topic2).First()).ToList();
        var inactive = content.InactiveQuestionOf(content.Topic1);
        var otherExam = content.Questions.Values.First(q => q.TopicId == content.OtherExamTopic.Id);
        Guid[] ids = [.. valid.Select(q => q.Id), inactive.Id, otherExam.Id, Guid.NewGuid()];

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, QuestionIds: ids), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct))!;
        quiz.Mode.ShouldBe("Search");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Select(q => q.QuestionId).Order().ShouldBe(valid.Select(q => q.Id).Order());
        var list = (await client.GetFromJsonAsync<List<QuizSummaryResponse>>(new Uri("/api/v1/quizzes?skip=0&take=1", UriKind.Relative), Ct))!;
        list[0].Mode.ShouldBe("Search");
    }

    [Fact]
    public async Task CreateQuiz_QuestionIdsRespectQuestionCount()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var ids = content.ActiveQuestionsOf(content.Topic1).Select(q => q.Id).ToList();

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 2, QuestionIds: ids), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct))!.Questions.Count.ShouldBe(2);
    }

    [Fact]
    public async Task CreateQuiz_QuestionIdsAllInvalid_Returns422()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        Guid[] ids = [content.InactiveQuestionOf(content.Topic1).Id, Guid.NewGuid()];

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, QuestionIds: ids), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_questions_available");
    }

    [Fact]
    public async Task CreateQuiz_InvalidQuestionIds_Returns400()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var one = content.ActiveQuestionsOf(content.Topic1).First().Id;
        List<Guid[]> cases =
        [
            [],
            [one, one],
            [Guid.Empty],
            [.. Enumerable.Range(0, Limits.MaxQuestionsPerQuiz + 1).Select(_ => Guid.NewGuid())],
        ];

        foreach (var ids in cases)
        {
            var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, QuestionIds: ids), Ct);
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact]
    public async Task CreateQuiz_QuestionIdsCombinedWithOtherFilters_Returns400()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        Guid[] ids = [content.ActiveQuestionsOf(content.Topic1).First().Id];
        var requests = new[]
        {
            new CreateQuizRequest(content.Exam.Id, null, 10, NotedOnly: true, QuestionIds: ids),
            new CreateQuizRequest(content.Exam.Id, null, 10, MistakesOnly: true, QuestionIds: ids),
            new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 10, QuestionIds: ids),
            new CreateQuizRequest(content.Exam.Id, null, 10, TopicIds: [content.Topic1.Id], QuestionIds: ids),
        };

        foreach (var request in requests)
        {
            (await client.PostAsJsonAsync(QuizzesUri, request, Ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    // ---- Sync ----

    [Fact]
    public async Task SyncQuiz_SearchModeWithoutTopic_CreatesIt()
    {
        var client = factory.CreateClientFor(NewUid());
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var questions = content.ActiveQuestionsOf(content.Topic1).Take(2).ToList();
        var request = new SyncQuizRequest(
            Guid.CreateVersion7(), content.Exam.Id, null, "Search", DateTimeOffset.UtcNow.AddMinutes(-10), [.. questions.Select(q => q.Id)], []);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var quiz = (await client.GetFromJsonAsync<QuizResponse>(new Uri($"/api/v1/quizzes/{request.Id}", UriKind.Relative), Ct))!;
        quiz.Mode.ShouldBe("Search");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Count.ShouldBe(2);
    }

    // ---- Helpers ----

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    /// <summary>An exam with one topic of its own, so each test searches in isolation.</summary>
    private async Task<(Exam Exam, Topic Topic, HttpClient Client)> StartAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var exam = Exam.Create($"search-{id}", $"Search {id}", "Test organization", "C1");
        var topic = Topic.Create(exam.Id, "topic-1", 7, "Search topic", null);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            db.AddRange(exam, topic);
            await db.SaveChangesAsync(Ct);
        }

        var client = factory.CreateClientFor(NewUid());
        (await client.GetFromJsonAsync<UserProfileResponse>(new Uri("/api/v1/me", UriKind.Relative), Ct)).ShouldNotBeNull();
        return (exam, topic, client);
    }

    private static Question NewQuestion(Topic topic, string statement, string explanation, string[] options, int correctIndex) =>
        Question.Create(
            topic.Id,
            $"search/{Guid.NewGuid():N}",
            statement,
            explanation,
            "CE art. 1",
            [.. options.Select((text, i) => new AnswerOptionData(text, i == correctIndex))]);

    private async Task<Question> AddQuestionAsync(
        Topic topic, string statement, string explanation = "Plain explanation", string[]? options = null, int correctIndex = 0)
    {
        var question = NewQuestion(topic, statement, explanation, options ?? ["Plain A", "Plain B"], correctIndex);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(question);
        await db.SaveChangesAsync(Ct);
        return question;
    }

    private async Task AddQuestionsAsync(Topic topic, int count, Func<int, string> statement)
    {
        var questions = Enumerable.Range(0, count)
            .Select(i => NewQuestion(topic, statement(i), "Plain explanation", ["Plain A", "Plain B"], 0))
            .ToList();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.AddRange(questions);
        await db.SaveChangesAsync(Ct);
    }

    private static async Task SaveNoteAsync(HttpClient client, Guid questionId, string text)
    {
        var response = await client.PutAsJsonAsync(
            new Uri($"/api/v1/questions/{questionId}/note", UriKind.Relative),
            new SaveQuestionNoteRequest(text, DateTimeOffset.UtcNow.AddMinutes(-1)),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<QuestionSearchResponse> SearchAsync(HttpClient client, Guid examId, string q)
    {
        var response = await client.GetAsync(SearchUri(examId, q), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<QuestionSearchResponse>(Ct))!;
    }
}
