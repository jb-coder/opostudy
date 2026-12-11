using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class QuestionNotesEndpointsTests(ApiFactory factory)
{
    private static readonly Uri NotesUri = new("/api/v1/question-notes", UriKind.Relative);
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);
    private static readonly Uri SyncUri = new("/api/v1/quizzes/sync", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Uri NoteUri(Guid questionId) => new($"/api/v1/questions/{questionId}/note", UriKind.Relative);

    // ---- PUT ----

    [Fact]
    public async Task SaveNote_NewNote_ReturnsItAndStoresTheRow()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var at = DateTimeOffset.UtcNow.AddMinutes(-5);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("  A trick  ", at), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!;
        body.QuestionId.ShouldBe(question.Id);
        body.ExamId.ShouldBe(content.Exam.Id);
        body.TopicId.ShouldBe(content.Topic1.Id);
        body.ContextTitle.ShouldBe(content.Topic1.Title);
        body.Statement.ShouldBe(question.Statement);
        body.Text.ShouldBe("A trick");
        body.UpdatedAt.ShouldBe(at, TimeSpan.FromMilliseconds(1));
        (await FindNoteAsync(userId, question.Id))!.Text.ShouldBe("A trick");
    }

    [Fact]
    public async Task SaveNote_LaterDate_UpdatesTheNote()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var first = DateTimeOffset.UtcNow.AddMinutes(-10);
        await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("one", first), Ct);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("two", first.AddMinutes(5)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!.Text.ShouldBe("two");
        (await FindNoteAsync(userId, question.Id))!.Text.ShouldBe("two");
    }

    [Fact]
    public async Task SaveNote_EarlierDate_KeepsAndReturnsTheServerNote()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var first = DateTimeOffset.UtcNow.AddMinutes(-10);
        await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("server", first), Ct);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("stale", first.AddMinutes(-5)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!;
        body.Text.ShouldBe("server");
        body.UpdatedAt.ShouldBe(first, TimeSpan.FromMilliseconds(1));
        (await FindNoteAsync(userId, question.Id))!.Text.ShouldBe("server");
    }

    [Fact]
    public async Task SaveNote_SameRequestTwice_GivesTheSameResult()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var request = new SaveQuestionNoteRequest("same", DateTimeOffset.UtcNow.AddMinutes(-1));

        var first = await (await client.PutAsJsonAsync(NoteUri(question.Id), request, Ct)).Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct);
        var second = await (await client.PutAsJsonAsync(NoteUri(question.Id), request, Ct)).Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct);

        second.ShouldBe(first);
        (await CountNotesAsync(userId)).ShouldBe(1);
    }

    [Fact]
    public async Task SaveNote_FutureDate_StoresTheServerTime()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var before = DateTimeOffset.UtcNow;

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("future", before.AddDays(3)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = (await FindNoteAsync(userId, question.Id))!;
        stored.UpdatedAt.ShouldBeGreaterThanOrEqualTo(before.AddSeconds(-1));
        stored.UpdatedAt.ShouldBeLessThanOrEqualTo(DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task SaveNote_EmptyText_DeletesTheNote(string? text)
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var first = DateTimeOffset.UtcNow.AddMinutes(-10);
        await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("to delete", first), Ct);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest(text, first.AddMinutes(1)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindNoteAsync(userId, question.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task SaveNote_DeleteWithEarlierDate_KeepsTheNoteAndReturnsIt()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var first = DateTimeOffset.UtcNow.AddMinutes(-10);
        await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("keep", first), Ct);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("", first.AddMinutes(-3)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!.Text.ShouldBe("keep");
        (await FindNoteAsync(userId, question.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task SaveNote_StoredNoteIsNewerThanTheWrite_UpdateAffectsNoRowAndReturnsTheServerNote()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var newer = DateTimeOffset.UtcNow.AddMinutes(30);
        await SeedNoteAsync(userId, question.Id, "newer", newer);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("older", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!;
        body.Text.ShouldBe("newer");
        body.UpdatedAt.ShouldBe(newer, TimeSpan.FromMilliseconds(1));
        var stored = (await FindNoteAsync(userId, question.Id))!;
        stored.Text.ShouldBe("newer");
        stored.UpdatedAt.ShouldBe(newer, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task SaveNote_StoredNoteIsNewerThanTheDelete_DeleteAffectsNoRowAndReturnsTheServerNote()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var newer = DateTimeOffset.UtcNow.AddMinutes(30);
        await SeedNoteAsync(userId, question.Id, "newer", newer);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest(null, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<QuestionNoteResponse>(Ct))!.Text.ShouldBe("newer");
        (await FindNoteAsync(userId, question.Id))!.Text.ShouldBe("newer");
    }

    [Fact]
    public async Task SaveNote_DeleteWithoutNote_ReturnsNoContent()
    {
        var (content, client, _) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest(null, DateTimeOffset.UtcNow), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SaveNote_UnknownQuestion_Returns404()
    {
        var (_, client, _) = await StartAsync();

        var response = await client.PutAsJsonAsync(NoteUri(Guid.NewGuid()), new SaveQuestionNoteRequest("x", DateTimeOffset.UtcNow), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
    }

    [Fact]
    public async Task SaveNote_InactiveQuestion_Returns404EvenToDelete()
    {
        var (content, client, _) = await StartAsync();
        var question = content.InactiveQuestionOf(content.Topic1);

        var save = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("x", DateTimeOffset.UtcNow), Ct);
        var delete = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("", DateTimeOffset.UtcNow), Ct);

        await save.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
        await delete.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
    }

    [Fact]
    public async Task SaveNote_QuestionOfInactiveExam_Returns404()
    {
        var (content, client, _) = await StartAsync();
        var question = content.Questions.Values.Single(q => q.TopicId == content.InactiveExamTopic.Id);

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("x", DateTimeOffset.UtcNow), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
    }

    [Fact]
    public async Task SaveNote_TextOfMaxLength_Succeeds()
    {
        var (content, client, _) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest(new string('a', 1000), DateTimeOffset.UtcNow), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SaveNote_TextTooLong_Returns400()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest(new string('a', 1001), DateTimeOffset.UtcNow), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("text");
        (await CountNotesAsync(userId)).ShouldBe(0);
    }

    [Fact]
    public async Task SaveNote_MissingDate_Returns400()
    {
        var (content, client, _) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("x", default), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("updatedAt");
    }

    [Fact]
    public async Task SaveNote_AtTheMaximum_Returns422ButStillUpdatesExistingNotes()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        await SeedNotesAsync(userId, content.Topic2.Id, Limits.MaxQuestionNotesPerUser - 1);
        (await client.PutAsJsonAsync(NoteUri(content.ActiveQuestionsOf(content.Topic2).First().Id), new SaveQuestionNoteRequest("last", DateTimeOffset.UtcNow.AddMinutes(-3)), Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountNotesAsync(userId)).ShouldBe(Limits.MaxQuestionNotesPerUser);

        var over = await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("2001", DateTimeOffset.UtcNow), Ct);
        var update = await client.PutAsJsonAsync(
            NoteUri(content.ActiveQuestionsOf(content.Topic2).First().Id), new SaveQuestionNoteRequest("edited", DateTimeOffset.UtcNow), Ct);

        await over.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "question_note.limit_reached");
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SaveNote_ConcurrentCreations_AllSucceedWithOneRow()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        var at = DateTimeOffset.UtcNow.AddMinutes(-1);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("same", at), Ct)));

        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.OK);
        (await CountNotesAsync(userId)).ShouldBe(1);
    }

    [Fact]
    public async Task SaveNote_ConcurrentCreationsOfDifferentNotesAtTheLimit_OnlyOneSucceeds()
    {
        var (content, client, userId) = await StartAsync();
        await SeedNotesAsync(userId, content.Topic2.Id, Limits.MaxQuestionNotesPerUser - 1);
        var questions = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).Take(5).ToList();
        questions.Count.ShouldBe(5);

        var responses = await Task.WhenAll(questions
            .Select(q => client.PutAsJsonAsync(NoteUri(q.Id), new SaveQuestionNoteRequest("race", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct)));

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity).ShouldBe(questions.Count - 1);
        (await CountNotesAsync(userId)).ShouldBe(Limits.MaxQuestionNotesPerUser);
    }

    [Fact]
    public async Task SaveNote_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync(NoteUri(Guid.NewGuid()), new SaveQuestionNoteRequest("x", DateTimeOffset.UtcNow), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SaveNote_OtherUserSameQuestion_CreatesTheirOwnNote()
    {
        var (content, client, userId) = await StartAsync();
        var question = content.ActiveQuestionsOf(content.Topic1).First();
        using var other = factory.CreateClientFor(NewUid());
        var otherId = (await other.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct))!.Id;

        await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("mine", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
        await other.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("theirs", DateTimeOffset.UtcNow.AddMinutes(-2)), Ct);

        (await FindNoteAsync(userId, question.Id))!.Text.ShouldBe("mine");
        (await FindNoteAsync(otherId, question.Id))!.Text.ShouldBe("theirs");
    }

    // ---- GET ----

    [Fact]
    public async Task GetNotes_ReturnsOnlyMineOrderedByDate()
    {
        var (content, client, _) = await StartAsync();
        var questions = content.ActiveQuestionsOf(content.Topic1).Take(2).ToList();
        var now = DateTimeOffset.UtcNow;
        await client.PutAsJsonAsync(NoteUri(questions[0].Id), new SaveQuestionNoteRequest("older", now.AddMinutes(-20)), Ct);
        await client.PutAsJsonAsync(NoteUri(questions[1].Id), new SaveQuestionNoteRequest("newer", now.AddMinutes(-10)), Ct);
        using var other = factory.CreateClientFor(NewUid());
        await other.PutAsJsonAsync(NoteUri(content.ActiveQuestionsOf(content.Topic2).First().Id), new SaveQuestionNoteRequest("not mine", now.AddMinutes(-1)), Ct);

        var notes = (await client.GetFromJsonAsync<List<QuestionNoteResponse>>(NotesUri, Ct))!;

        notes.Select(n => n.Text).ShouldBe(["newer", "older"]);
        notes[0].QuestionId.ShouldBe(questions[1].Id);
        notes[0].ExamId.ShouldBe(content.Exam.Id);
        notes[0].TopicId.ShouldBe(content.Topic1.Id);
        notes[0].ContextTitle.ShouldBe(content.Topic1.Title);
        notes[0].Statement.ShouldBe(questions[1].Statement);
    }

    [Fact]
    public async Task GetNotes_ExcludesInactiveQuestions()
    {
        var (content, client, _) = await StartAsync();
        var questions = content.ActiveQuestionsOf(content.Topic1).Take(2).ToList();
        foreach (var question in questions)
        {
            await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("n", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
        }

        await DeactivateAsync(questions[0].Id);

        var notes = (await client.GetFromJsonAsync<List<QuestionNoteResponse>>(NotesUri, Ct))!;

        notes.Select(n => n.QuestionId).ShouldBe([questions[1].Id]);
    }

    [Fact]
    public async Task GetNotes_PracticalCaseQuestion_HasCaseTitleAndNoTopic()
    {
        var (content, client, _) = await StartAsync();
        var testCase = await ContentSeeder.SeedTestCaseAsync(factory.Services, content);
        var question = testCase.Questions[0];
        (await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("case note", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var notes = (await client.GetFromJsonAsync<List<QuestionNoteResponse>>(NotesUri, Ct))!;

        var note = notes.ShouldHaveSingleItem();
        note.TopicId.ShouldBeNull();
        note.ContextTitle.ShouldBe(testCase.Case.Title);
        note.ExamId.ShouldBe(content.Exam.Id);
    }

    [Fact]
    public async Task GetNotes_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        (await client.GetAsync(NotesUri, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- NotedOnly ----

    [Fact]
    public async Task CreateQuiz_NotedOnlyByExam_UsesOnlyTopicQuestionsWithNote()
    {
        var (content, client, _) = await StartAsync();
        var testCase = await ContentSeeder.SeedTestCaseAsync(factory.Services, content);
        var topic1 = content.ActiveQuestionsOf(content.Topic1).First();
        var topic2 = content.ActiveQuestionsOf(content.Topic2).First();
        var at = DateTimeOffset.UtcNow.AddMinutes(-1);
        foreach (var id in new[] { topic1.Id, topic2.Id, testCase.Questions[0].Id })
        {
            await client.PutAsJsonAsync(NoteUri(id), new SaveQuestionNoteRequest("n", at), Ct);
        }

        var quiz = await CreateQuizAsync(client, new CreateQuizRequest(content.Exam.Id, null, 10, NotedOnly: true));

        quiz.Mode.ShouldBe("Notes");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Select(q => q.QuestionId).Order().ShouldBe(new[] { topic1.Id, topic2.Id }.Order());
        var list = (await client.GetFromJsonAsync<List<QuizSummaryResponse>>(new Uri("/api/v1/quizzes?skip=0&take=1", UriKind.Relative), Ct))!;
        list[0].Mode.ShouldBe("Notes");
    }

    [Fact]
    public async Task CreateQuiz_NotedOnlyByTopic_LimitsToTheTopicAndTheCount()
    {
        var (content, client, _) = await StartAsync();
        var at = DateTimeOffset.UtcNow.AddMinutes(-1);
        var topic1Questions = content.ActiveQuestionsOf(content.Topic1).Take(3).ToList();
        foreach (var question in topic1Questions.Append(content.ActiveQuestionsOf(content.Topic2).First()))
        {
            await client.PutAsJsonAsync(NoteUri(question.Id), new SaveQuestionNoteRequest("n", at), Ct);
        }

        var quiz = await CreateQuizAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 2, NotedOnly: true));

        quiz.Mode.ShouldBe("Notes");
        quiz.TopicId.ShouldBe(content.Topic1.Id);
        quiz.Questions.Count.ShouldBe(2);
        quiz.Questions.ShouldAllBe(q => topic1Questions.Any(t => t.Id == q.QuestionId));
    }

    [Fact]
    public async Task CreateQuiz_NotedOnlyWithoutNotes_Returns422()
    {
        var (content, client, _) = await StartAsync();

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, NotedOnly: true), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_notes");
    }

    [Fact]
    public async Task CreateQuiz_NotedOnlyWithOnlyOtherUsersNotes_Returns422()
    {
        var (content, client, _) = await StartAsync();
        using var other = factory.CreateClientFor(NewUid());
        await other.PutAsJsonAsync(NoteUri(content.ActiveQuestionsOf(content.Topic1).First().Id), new SaveQuestionNoteRequest("n", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, NotedOnly: true), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_notes");
    }

    [Fact]
    public async Task CreateQuiz_NotedOnlyWithBookmarkedOnly_Returns400()
    {
        var (content, client, _) = await StartAsync();

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 10, BookmarkedOnly: true, NotedOnly: true), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---- Sync ----

    [Fact]
    public async Task SyncQuiz_NotesModeWithoutTopic_CreatesIt()
    {
        var (content, client, _) = await StartAsync();
        var questions = content.ActiveQuestionsOf(content.Topic1).Take(2).ToList();
        var request = new SyncQuizRequest(
            Guid.CreateVersion7(), content.Exam.Id, null, "Notes", DateTimeOffset.UtcNow.AddMinutes(-10), [.. questions.Select(q => q.Id)], []);

        var response = await client.PostAsJsonAsync(SyncUri, request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var quiz = (await client.GetFromJsonAsync<QuizResponse>(new Uri($"/api/v1/quizzes/{request.Id}", UriKind.Relative), Ct))!;
        quiz.Mode.ShouldBe("Notes");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Count.ShouldBe(2);
    }

    // ---- Account deletion ----

    [Fact]
    public async Task DeleteMe_WithNotes_DeletesThem()
    {
        var (content, client, userId) = await StartAsync();
        await client.PutAsJsonAsync(NoteUri(content.ActiveQuestionsOf(content.Topic1).First().Id), new SaveQuestionNoteRequest("n", DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
        (await CountNotesAsync(userId)).ShouldBe(1);

        (await client.DeleteAsync(MeUri, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await CountNotesAsync(userId)).ShouldBe(0);
    }

    // ---- Helpers ----

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private async Task<(SeededContent Content, HttpClient Client, Guid UserId)> StartAsync()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var client = factory.CreateClientFor(NewUid());
        var me = await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        return (content, client, me!.Id);
    }

    private static async Task<QuizResponse> CreateQuizAsync(HttpClient client, CreateQuizRequest request)
    {
        var response = await client.PostAsJsonAsync(QuizzesUri, request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<QuizResponse>(Ct))!;
    }

    private async Task<QuestionNote?> FindNoteAsync(Guid userId, Guid questionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        return await db.QuestionNotes.AsNoTracking().FirstOrDefaultAsync(n => n.UserId == userId && n.QuestionId == questionId, Ct);
    }

    /// <summary>Writes a note straight into the database (the API clamps future dates, so this is the only way to get one newer than a request).</summary>
    private async Task SeedNoteAsync(Guid userId, Guid questionId, string text, DateTimeOffset updatedAt)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.QuestionNotes.Add(QuestionNote.Create(userId, questionId, text, updatedAt));
        await db.SaveChangesAsync(Ct);
    }

    private async Task<int> CountNotesAsync(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        return await db.QuestionNotes.CountAsync(n => n.UserId == userId, Ct);
    }

    /// <summary>Seeds <paramref name="count"/> new questions in the topic, each with a note of the user.</summary>
    private async Task SeedNotesAsync(Guid userId, Guid topicId, int count)
    {
        var id = Guid.NewGuid().ToString("N");
        var questions = Enumerable.Range(0, count)
            .Select(i => Question.Create(topicId, $"{id}/bulk/{i}", $"Bulk statement {i}?", "Bulk explanation", "Bulk reference", [new("A", true), new("B", false)]))
            .ToList();
        var notes = questions.Select(q => QuestionNote.Create(userId, q.Id, "bulk", DateTimeOffset.UtcNow.AddDays(-1))).ToList();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.AddRange(questions);
        await db.SaveChangesAsync(Ct);
        db.AddRange(notes);
        await db.SaveChangesAsync(Ct);
    }

    private async Task DeactivateAsync(Guid questionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        var question = await db.Questions.SingleAsync(q => q.Id == questionId, Ct);
        question.Deactivate();
        await db.SaveChangesAsync(Ct);
    }
}
