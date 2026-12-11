using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Tests.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Notes;

public sealed class QuestionNoteStoreTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TempDatabase _temp = new();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly IOfflineContentStore _content = Substitute.For<IOfflineContentStore>();
    private readonly IQuestionNoteSync _sync = Substitute.For<IQuestionNoteSync>();
    private readonly QuestionNoteStore _sut;

    public QuestionNoteStoreTests()
    {
        _auth.UserId.Returns("user-a");
        _sut = new QuestionNoteStore(_temp.Database, _auth, _time, _content, _sync, NullLogger<QuestionNoteStore>.Instance);
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static QuestionNoteDraft Draft(int topic = 1, int question = 1, Guid? examId = null, Guid? topicId = null, string? title = null) =>
        new(OfflineTestData.QuestionId(topic, question), examId ?? ExamId, topicId, title, $"Pregunta {topic}.{question}");

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(Ct);
    }

    [Fact]
    public async Task SaveAsync_NewNote_IsReadBackAndMarkedAsPending()
    {
        await _sut.SaveAsync(Draft(topicId: OfflineTestData.TopicId(1), title: "Tema 1"), "Regla mnemotécnica", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("Regla mnemotécnica");
        (await _sut.PendingCountAsync(Ct)).ShouldBe(1);
        var listed = (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem();
        listed.TopicId.ShouldBe(OfflineTestData.TopicId(1));
        listed.ContextTitle.ShouldBe("Tema 1");
        listed.Statement.ShouldBe("Pregunta 1.1");
        listed.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task SaveAsync_ExistingNote_ReplacesTheTextAndTheDate()
    {
        await _sut.SaveAsync(Draft(), "Primera", Ct);
        _time.Advance(TimeSpan.FromMinutes(5));

        await _sut.SaveAsync(Draft(), "Segunda", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("Segunda");
        (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem().UpdatedAt.ShouldBe(Now.AddMinutes(5));
    }

    [Fact]
    public async Task SaveAsync_TextWithBlanksAtTheEnds_StoresItTrimmed()
    {
        await _sut.SaveAsync(Draft(), "  con espacios \n", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("con espacios");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveAsync_EmptyText_StopsReadingTheNoteButKeepsTheDeletionPending(string? text)
    {
        await _sut.SaveAsync(Draft(), "Algo", Ct);

        await _sut.SaveAsync(Draft(), text, Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBeNull();
        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
        (await _sut.CountAsync(ExamId, Ct)).ShouldBe(0);
        (await _sut.PendingCountAsync(Ct)).ShouldBe(1);
        (await ScalarAsync("SELECT COUNT(*) FROM question_notes WHERE text IS NULL AND dirty = 1")).ShouldBe(1L);
    }

    [Fact]
    public async Task SaveAsync_EmptyTextWithoutNote_DoesNothing()
    {
        var changed = false;
        _sut.Changed += (_, _) => changed = true;

        await _sut.SaveAsync(Draft(), "", Ct);

        (await ScalarAsync("SELECT COUNT(*) FROM question_notes")).ShouldBe(0L);
        changed.ShouldBeFalse();
        await _sync.DidNotReceiveWithAnyArgs().FlushAsync(Ct);
    }

    [Fact]
    public async Task SaveAsync_TextOverTheMaximum_ThrowsAndStoresNothing()
    {
        var ex = await Should.ThrowAsync<QuestionNoteException>(() => _sut.SaveAsync(Draft(), new string('a', 1001), Ct));

        ex.Message.ShouldBe("La nota no puede superar los 1000 caracteres.");
        (await ScalarAsync("SELECT COUNT(*) FROM question_notes")).ShouldBe(0L);
    }

    [Fact]
    public async Task SaveAsync_TextOfExactlyTheMaximum_IsAccepted()
    {
        await _sut.SaveAsync(Draft(), new string('a', 1000), Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct))!.Length.ShouldBe(1000);
    }

    private async Task SeedNotesAsync(int count)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        for (var i = 0; i < count; i++)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)transaction;
            command.CommandText = "INSERT INTO question_notes VALUES ('user-a', $q, $e, NULL, NULL, 's', 'n', 'x', 0)";
            command.Parameters.AddWithValue("$q", Guid.NewGuid().ToString("D"));
            command.Parameters.AddWithValue("$e", ExamId.ToString("D"));
            await command.ExecuteNonQueryAsync(Ct);
        }

        await transaction.CommitAsync(Ct);
    }

    [Fact]
    public async Task SaveAsync_TheNoteNumber2001_ThrowsTheLimitMessage()
    {
        await SeedNotesAsync(QuestionNoteTexts.MaxNotes);

        var ex = await Should.ThrowAsync<QuestionNoteException>(() => _sut.SaveAsync(Draft(), "Una más", Ct));

        ex.Message.ShouldBe("Has llegado al máximo de 2000 notas.");
        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task SaveAsync_EditingAnExistingNoteAtTheLimit_IsAllowed()
    {
        await SeedNotesAsync(QuestionNoteTexts.MaxNotes - 1);
        await _sut.SaveAsync(Draft(), "Última", Ct);

        await _sut.SaveAsync(Draft(), "Última editada", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("Última editada");
    }

    [Fact]
    public async Task SaveAsync_WithoutSession_WritesNothing()
    {
        _auth.UserId.Returns((string?)null);

        await _sut.SaveAsync(Draft(), "Nota", Ct);

        (await ScalarAsync("SELECT COUNT(*) FROM question_notes")).ShouldBe(0L);
        await _sync.DidNotReceiveWithAnyArgs().FlushAsync(Ct);
    }

    [Fact]
    public async Task Reads_WithoutSession_AreEmpty()
    {
        await _sut.SaveAsync(Draft(), "Nota", Ct);
        _auth.UserId.Returns((string?)null);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBeNull();
        (await _sut.GetManyAsync([OfflineTestData.QuestionId(1, 1)], Ct)).ShouldBeEmpty();
        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
        (await _sut.CountAsync(ExamId, Ct)).ShouldBe(0);
        (await _sut.PendingCountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Reads_AnotherUser_NeverSeeTheNotesOfTheFirst()
    {
        await _sut.SaveAsync(Draft(), "De A", Ct);
        _auth.UserId.Returns("user-b");

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBeNull();
        (await _sut.GetManyAsync([OfflineTestData.QuestionId(1, 1)], Ct)).ShouldBeEmpty();
        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
        (await _sut.PendingCountAsync(Ct)).ShouldBe(0);

        await _sut.SaveAsync(Draft(), "De B", Ct);
        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("De B");
        _auth.UserId.Returns("user-a");
        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("De A");
    }

    [Fact]
    public async Task GetManyAsync_ReturnsOnlyTheRequestedQuestionsThatHaveANote()
    {
        await _sut.SaveAsync(Draft(1, 1), "Uno", Ct);
        await _sut.SaveAsync(Draft(1, 2), "Dos", Ct);
        await _sut.SaveAsync(Draft(1, 3), "Tres", Ct);

        var notes = await _sut.GetManyAsync([OfflineTestData.QuestionId(1, 1), OfflineTestData.QuestionId(1, 3), OfflineTestData.QuestionId(2, 1)], Ct);

        notes.Count.ShouldBe(2);
        notes[OfflineTestData.QuestionId(1, 1)].ShouldBe("Uno");
        notes[OfflineTestData.QuestionId(1, 3)].ShouldBe("Tres");
    }

    [Fact]
    public async Task GetManyAsync_NoIds_ReturnsEmpty() =>
        (await _sut.GetManyAsync([], Ct)).ShouldBeEmpty();

    [Fact]
    public async Task ListAsync_FiltersByExamAndOrdersByLatestEditFirst()
    {
        var otherExam = Guid.Parse("11111111-0000-0000-0000-000000000009");
        await _sut.SaveAsync(Draft(1, 1), "Antigua", Ct);
        _time.Advance(TimeSpan.FromMinutes(1));
        await _sut.SaveAsync(Draft(1, 2), "Reciente", Ct);
        _time.Advance(TimeSpan.FromMinutes(1));
        await _sut.SaveAsync(Draft(2, 1, otherExam), "Otra oposición", Ct);

        var notes = await _sut.ListAsync(ExamId, Ct);

        notes.Select(n => n.Text).ShouldBe(["Reciente", "Antigua"]);
        (await _sut.CountAsync(ExamId, Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task SaveAsync_DraftWithoutTopic_CompletesTheTopicFromTheOfflineCopy()
    {
        _content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(OfflineTestData.Content());

        await _sut.SaveAsync(Draft(2, 1), "Nota", Ct);

        var note = (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem();
        note.TopicId.ShouldBe(OfflineTestData.TopicId(2));
        note.ContextTitle.ShouldBe("Tema 2");
    }

    [Fact]
    public async Task SaveAsync_DraftWithTopicAndTitle_DoesNotReadTheOfflineCopy()
    {
        await _sut.SaveAsync(Draft(1, 1, topicId: OfflineTestData.TopicId(1), title: "Mi tema"), "Nota", Ct);

        await _content.DidNotReceiveWithAnyArgs().GetAsync(default, Ct);
        (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem().ContextTitle.ShouldBe("Mi tema");
    }

    [Fact]
    public async Task SaveAsync_QuestionNotInTheOfflineCopy_KeepsTheTopicEmpty()
    {
        _content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(OfflineTestData.Content(topics: 1));

        await _sut.SaveAsync(Draft(5, 5), "Nota de supuesto", Ct);

        var note = (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem();
        note.TopicId.ShouldBeNull();
        note.ContextTitle.ShouldBeNull();
    }

    [Fact]
    public async Task SaveAsync_OfflineCopyFails_StillSavesTheNote()
    {
        _content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns<Task<OpoStudy.Contracts.Offline.OfflineContentResponse?>>(_ => throw new InvalidOperationException("boom"));

        await _sut.SaveAsync(Draft(), "Nota", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("Nota");
    }

    [Fact]
    public async Task SaveAsync_EditWithoutTopic_KeepsTheTopicAlreadyStored()
    {
        await _sut.SaveAsync(Draft(1, 1, topicId: OfflineTestData.TopicId(1), title: "Tema 1"), "Uno", Ct);

        await _sut.SaveAsync(Draft(1, 1), "Dos", Ct);

        var note = (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem();
        note.TopicId.ShouldBe(OfflineTestData.TopicId(1));
        note.ContextTitle.ShouldBe("Tema 1");
    }

    [Fact]
    public async Task SaveAsync_Saved_RaisesChangedWithTheQuestionIdAndAsksForABackgroundSend()
    {
        var raised = new List<Guid>();
        _sut.Changed += (_, id) => raised.Add(id);

        await _sut.SaveAsync(Draft(1, 2), "Nota", Ct);

        raised.ShouldBe([OfflineTestData.QuestionId(1, 2)]);
        await _sync.Received(1).FlushAsync(CancellationToken.None);
    }

    [Fact]
    public async Task SaveAsync_DeleteOfAnExistingNote_RaisesChanged()
    {
        await _sut.SaveAsync(Draft(), "Nota", Ct);
        var raised = 0;
        _sut.Changed += (_, _) => raised++;

        await _sut.SaveAsync(Draft(), null, Ct);

        raised.ShouldBe(1);
    }

    [Fact]
    public async Task SaveAsync_BackgroundSendFails_DoesNotFailTheSave()
    {
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns<Task<bool>>(_ => throw new InvalidOperationException("boom"));

        await _sut.SaveAsync(Draft(), "Nota", Ct);

        (await _sut.GetAsync(OfflineTestData.QuestionId(1, 1), Ct)).ShouldBe("Nota");
    }

    [Fact]
    public async Task DeleteUserDataAsync_RemovesOnlyThatUsersNotes()
    {
        await _sut.SaveAsync(Draft(1, 1), "De A", Ct);
        _auth.UserId.Returns("user-b");
        await _sut.SaveAsync(Draft(1, 1), "De B", Ct);

        await _sut.DeleteUserDataAsync("user-a", Ct);

        (await ScalarAsync("SELECT COUNT(*) FROM question_notes WHERE user_id = 'user-a'")).ShouldBe(0L);
        (await ScalarAsync("SELECT COUNT(*) FROM question_notes WHERE user_id = 'user-b'")).ShouldBe(1L);
    }
}
