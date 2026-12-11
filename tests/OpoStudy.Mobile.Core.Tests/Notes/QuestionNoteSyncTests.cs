using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Questions;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Tests.Offline;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Notes;

public sealed class QuestionNoteSyncTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;
    private static readonly DateTimeOffset T0 = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TempDatabase _temp = new();
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly QuestionNoteSync _sut;

    public QuestionNoteSyncTests()
    {
        _auth.UserId.Returns("user-a");
        _sut = new QuestionNoteSync(_api, _temp.Database, _auth, NullLogger<QuestionNoteSync>.Instance);
    }

    public void Dispose()
    {
        _sut.Dispose();
        _temp.Dispose();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid Q(int n) => OfflineTestData.QuestionId(1, n);

    private async Task InsertAsync(string user, int question, string? text, DateTimeOffset updatedAt, bool dirty, Guid? topicId = null)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO question_notes VALUES ($u, $q, $e, $t, $c, $s, $text, $at, $d)";
        command.Parameters.AddWithValue("$u", user);
        command.Parameters.AddWithValue("$q", Q(question).ToString("D"));
        command.Parameters.AddWithValue("$e", ExamId.ToString("D"));
        command.Parameters.AddWithValue("$t", topicId is { } id ? id.ToString("D") : DBNull.Value);
        command.Parameters.AddWithValue("$c", DBNull.Value);
        command.Parameters.AddWithValue("$s", $"Pregunta {question}");
        command.Parameters.AddWithValue("$text", (object?)text ?? DBNull.Value);
        command.Parameters.AddWithValue("$at", updatedAt.ToString("O"));
        command.Parameters.AddWithValue("$d", dirty ? 1 : 0);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<(string? Text, long Dirty, string UpdatedAt, string? TopicId, string Statement)?> RowAsync(string user, int question)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT text, dirty, updated_at, topic_id, statement FROM question_notes WHERE user_id = $u AND question_id = $q";
        command.Parameters.AddWithValue("$u", user);
        command.Parameters.AddWithValue("$q", Q(question).ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(Ct);
        if (!await reader.ReadAsync(Ct))
        {
            return null;
        }

        return (reader.IsDBNull(0) ? null : reader.GetString(0), reader.GetInt64(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4));
    }

    private async Task<long> CountAsync(string user)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM question_notes WHERE user_id = $u";
        command.Parameters.AddWithValue("$u", user);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static QuestionNoteResponse Server(int question, string text, DateTimeOffset updatedAt, Guid? topicId = null, string? title = null) =>
        new(Q(question), ExamId, topicId, title, $"Servidor {question}", text, updatedAt);

    private static ApiResponse<QuestionNoteResponse> Reply(HttpStatusCode status, QuestionNoteResponse? content = null) =>
        new ApiResponse<QuestionNoteResponse>(
            new HttpResponseMessage(status) { RequestMessage = new HttpRequestMessage(HttpMethod.Put, "http://localhost/api/v1/questions/x/note") },
            content,
            new RefitSettings());

    private static async Task<IApiResponse<QuestionNoteResponse>> ErrorReplyAsync(HttpStatusCode status, string? code)
    {
        var error = await OfflineTestData.ApiExceptionAsync(status, code);
        return new ApiResponse<QuestionNoteResponse>(
            new HttpResponseMessage(status) { RequestMessage = new HttpRequestMessage(HttpMethod.Put, "http://localhost/api/v1/questions/x/note") },
            null,
            new RefitSettings(),
            error);
    }

    private void GivenReply(int question, IApiResponse<QuestionNoteResponse> reply) =>
        _api.SaveQuestionNoteAsync(Q(question), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(reply));

    [Fact]
    public async Task FlushAsync_ServerAnswers200_StoresWhatTheServerReturnedAndClearsDirty()
    {
        await InsertAsync("user-a", 1, "Local", T0, dirty: true);
        var serverDate = T0.AddMinutes(10);
        GivenReply(1, Reply(HttpStatusCode.OK, Server(1, "Del servidor", serverDate, OfflineTestData.TopicId(1), "Tema 1")));

        var pending = await _sut.FlushAsync(Ct);

        pending.ShouldBeFalse();
        var row = (await RowAsync("user-a", 1))!.Value;
        row.Text.ShouldBe("Del servidor");
        row.Dirty.ShouldBe(0L);
        row.UpdatedAt.ShouldBe(serverDate.ToString("O"));
        row.TopicId.ShouldBe(OfflineTestData.TopicId(1).ToString("D"));
        row.Statement.ShouldBe("Servidor 1");
    }

    [Fact]
    public async Task FlushAsync_Sends_TheTextAndTheEditDate()
    {
        await InsertAsync("user-a", 1, "Mi nota", T0, dirty: true);
        GivenReply(1, Reply(HttpStatusCode.OK, Server(1, "Mi nota", T0)));

        await _sut.FlushAsync(Ct);

        await _api.Received(1).SaveQuestionNoteAsync(Q(1), Arg.Is<SaveQuestionNoteRequest>(r => r.Text == "Mi nota" && r.UpdatedAt == T0), Ct);
    }

    [Fact]
    public async Task FlushAsync_PendingDeletionAnswered204_RemovesTheRow()
    {
        await InsertAsync("user-a", 1, null, T0, dirty: true);
        GivenReply(1, Reply(HttpStatusCode.NoContent));

        (await _sut.FlushAsync(Ct)).ShouldBeFalse();

        (await RowAsync("user-a", 1)).ShouldBeNull();
        await _api.Received(1).SaveQuestionNoteAsync(Q(1), Arg.Is<SaveQuestionNoteRequest>(r => r.Text == null), Ct);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "question.not_found")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "question_note.limit_reached")]
    [InlineData(HttpStatusCode.BadRequest, null)]
    public async Task FlushAsync_ServerRejectsTheNote_DropsItAndContinuesWithTheNext(HttpStatusCode status, string? code)
    {
        await InsertAsync("user-a", 1, "Rechazada", T0, dirty: true);
        await InsertAsync("user-a", 2, "Buena", T0.AddMinutes(1), dirty: true);
        GivenReply(1, await ErrorReplyAsync(status, code));
        GivenReply(2, Reply(HttpStatusCode.OK, Server(2, "Buena", T0.AddMinutes(1))));

        (await _sut.FlushAsync(Ct)).ShouldBeFalse();

        (await RowAsync("user-a", 1)).ShouldBeNull();
        (await RowAsync("user-a", 2))!.Value.Dirty.ShouldBe(0L);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.MethodNotAllowed)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task FlushAsync_RetryableStatus_KeepsTheNoteAndStopsTheLoop(HttpStatusCode status)
    {
        await InsertAsync("user-a", 1, "Primera", T0, dirty: true);
        await InsertAsync("user-a", 2, "Segunda", T0.AddMinutes(1), dirty: true);
        GivenReply(1, await ErrorReplyAsync(status, null));

        (await _sut.FlushAsync(Ct)).ShouldBeTrue();

        (await RowAsync("user-a", 1))!.Value.Dirty.ShouldBe(1L);
        (await RowAsync("user-a", 2))!.Value.Dirty.ShouldBe(1L);
        await _api.DidNotReceive().SaveQuestionNoteAsync(Q(2), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FlushAsync_NoConnection_KeepsTheNotesAndStops()
    {
        await InsertAsync("user-a", 1, "Primera", T0, dirty: true);
        await InsertAsync("user-a", 2, "Segunda", T0.AddMinutes(1), dirty: true);
        _api.SaveQuestionNoteAsync(Arg.Any<Guid>(), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("no route"));

        (await _sut.FlushAsync(Ct)).ShouldBeTrue();

        (await RowAsync("user-a", 1))!.Value.Dirty.ShouldBe(1L);
        await _api.Received(1).SaveQuestionNoteAsync(Arg.Any<Guid>(), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FlushAsync_UnexpectedFailure_KeepsTheNoteAndDoesNotThrow()
    {
        await InsertAsync("user-a", 1, "Primera", T0, dirty: true);
        _api.SaveQuestionNoteAsync(Arg.Any<Guid>(), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("token"));

        (await _sut.FlushAsync(Ct)).ShouldBeTrue();

        (await RowAsync("user-a", 1))!.Value.Dirty.ShouldBe(1L);
    }

    [Fact]
    public async Task FlushAsync_NoteEditedWhileSending_IsNotOverwrittenByTheAnswer()
    {
        await InsertAsync("user-a", 1, "Antes", T0, dirty: true);
        _api.SaveQuestionNoteAsync(Q(1), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                // The user edits the note while the request is in flight.
                await using var connection = await _temp.Database.OpenAsync(Ct);
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE question_notes SET text = 'Después', updated_at = $at, dirty = 1";
                command.Parameters.AddWithValue("$at", T0.AddMinutes(5).ToString("O"));
                await command.ExecuteNonQueryAsync(Ct);
                return (IApiResponse<QuestionNoteResponse>)Reply(HttpStatusCode.OK, Server(1, "Antes", T0));
            });

        (await _sut.FlushAsync(Ct)).ShouldBeTrue();

        var row = (await RowAsync("user-a", 1))!.Value;
        row.Text.ShouldBe("Después");
        row.Dirty.ShouldBe(1L);
    }

    [Fact]
    public async Task FlushAsync_DeletionRequestedWhileSendingAnEdit_KeepsThePendingDeletion()
    {
        await InsertAsync("user-a", 1, "Antes", T0, dirty: true);
        _api.SaveQuestionNoteAsync(Q(1), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                await using var connection = await _temp.Database.OpenAsync(Ct);
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE question_notes SET text = NULL, updated_at = $at, dirty = 1";
                command.Parameters.AddWithValue("$at", T0.AddMinutes(5).ToString("O"));
                await command.ExecuteNonQueryAsync(Ct);
                return (IApiResponse<QuestionNoteResponse>)Reply(HttpStatusCode.OK, Server(1, "Antes", T0));
            });

        await _sut.FlushAsync(Ct);

        var row = (await RowAsync("user-a", 1))!.Value;
        row.Text.ShouldBeNull();
        row.Dirty.ShouldBe(1L);
    }

    [Fact]
    public async Task FlushAsync_SendsTheOldestEditFirst()
    {
        await InsertAsync("user-a", 2, "Nueva", T0.AddMinutes(9), dirty: true);
        await InsertAsync("user-a", 1, "Vieja", T0, dirty: true);
        var order = new List<Guid>();
        _api.SaveQuestionNoteAsync(Arg.Any<Guid>(), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                order.Add(call.Arg<Guid>());
                return Task.FromResult<IApiResponse<QuestionNoteResponse>>(Reply(HttpStatusCode.NoContent));
            });

        await _sut.FlushAsync(Ct);

        order.ShouldBe([Q(1), Q(2)]);
    }

    [Fact]
    public async Task FlushAsync_NothingPending_DoesNotCallTheApi()
    {
        await InsertAsync("user-a", 1, "Limpia", T0, dirty: false);

        (await _sut.FlushAsync(Ct)).ShouldBeFalse();

        await _api.DidNotReceiveWithAnyArgs().SaveQuestionNoteAsync(default, default!, Ct);
    }

    [Fact]
    public async Task FlushAsync_WithoutSession_DoesNotCallTheApi()
    {
        await InsertAsync("user-a", 1, "Pendiente", T0, dirty: true);
        _auth.UserId.Returns((string?)null);

        (await _sut.FlushAsync(Ct)).ShouldBeFalse();

        await _api.DidNotReceiveWithAnyArgs().SaveQuestionNoteAsync(default, default!, Ct);
    }

    [Fact]
    public async Task FlushAsync_OnlySendsTheNotesOfTheCurrentUser()
    {
        await InsertAsync("user-a", 1, "Mía", T0, dirty: true);
        await InsertAsync("user-b", 2, "Ajena", T0, dirty: true);
        GivenReply(1, Reply(HttpStatusCode.NoContent));

        await _sut.FlushAsync(Ct);

        await _api.DidNotReceive().SaveQuestionNoteAsync(Q(2), Arg.Any<SaveQuestionNoteRequest>(), Arg.Any<CancellationToken>());
        (await RowAsync("user-b", 2))!.Value.Dirty.ShouldBe(1L);
    }

    [Fact]
    public async Task PullAsync_ReplacesTheCleanNotesWithTheServersList()
    {
        await InsertAsync("user-a", 1, "Vieja limpia", T0, dirty: false);
        await InsertAsync("user-a", 2, "Borrada en el servidor", T0, dirty: false);
        _api.GetQuestionNotesAsync(Arg.Any<CancellationToken>()).Returns(
        [
            Server(1, "Nueva del servidor", T0.AddHours(1), OfflineTestData.TopicId(1), "Tema 1"),
            Server(3, "Tercera", T0, null, "Supuesto"),
        ]);

        await _sut.PullAsync(Ct);

        (await RowAsync("user-a", 1))!.Value.Text.ShouldBe("Nueva del servidor");
        (await RowAsync("user-a", 2)).ShouldBeNull();
        var third = (await RowAsync("user-a", 3))!.Value;
        third.Text.ShouldBe("Tercera");
        third.Dirty.ShouldBe(0L);
        third.TopicId.ShouldBeNull();
    }

    [Fact]
    public async Task PullAsync_PendingLocalEdit_IsKeptOverTheServersVersion()
    {
        await InsertAsync("user-a", 1, "Editada sin conexión", T0.AddHours(2), dirty: true);
        await InsertAsync("user-a", 2, null, T0, dirty: true);
        _api.GetQuestionNotesAsync(Arg.Any<CancellationToken>()).Returns(
        [
            Server(1, "Del servidor", T0),
            Server(2, "También del servidor", T0),
        ]);

        await _sut.PullAsync(Ct);

        (await RowAsync("user-a", 1))!.Value.Text.ShouldBe("Editada sin conexión");
        (await RowAsync("user-a", 1))!.Value.Dirty.ShouldBe(1L);
        (await RowAsync("user-a", 2))!.Value.Text.ShouldBeNull();
    }

    [Fact]
    public async Task PullAsync_DoesNotTouchTheNotesOfAnotherUser()
    {
        await InsertAsync("user-b", 1, "De B", T0, dirty: false);
        _api.GetQuestionNotesAsync(Arg.Any<CancellationToken>()).Returns([Server(2, "De A", T0)]);

        await _sut.PullAsync(Ct);

        (await RowAsync("user-b", 1))!.Value.Text.ShouldBe("De B");
        (await CountAsync("user-a")).ShouldBe(1L);
    }

    [Fact]
    public async Task PullAsync_NoConnection_KeepsTheLocalNotes()
    {
        await InsertAsync("user-a", 1, "Local", T0, dirty: false);
        _api.GetQuestionNotesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("no route"));

        await _sut.PullAsync(Ct);

        (await RowAsync("user-a", 1))!.Value.Text.ShouldBe("Local");
    }

    [Fact]
    public async Task PullAsync_ServerError_KeepsTheLocalNotesAndDoesNotThrow()
    {
        await InsertAsync("user-a", 1, "Local", T0, dirty: false);
        _api.GetQuestionNotesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await OfflineTestData.ApiExceptionAsync(HttpStatusCode.InternalServerError));

        await _sut.PullAsync(Ct);

        (await RowAsync("user-a", 1))!.Value.Text.ShouldBe("Local");
    }

    [Fact]
    public async Task PullAsync_WithoutSession_DoesNotCallTheApi()
    {
        _auth.UserId.Returns((string?)null);

        await _sut.PullAsync(Ct);

        await _api.DidNotReceive().GetQuestionNotesAsync(Arg.Any<CancellationToken>());
    }
}
