using System.Globalization;
using System.Net;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Questions;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;

using Refit;

namespace OpoStudy.Mobile.Core.Notes;

/// <summary>Sends the pending notes and replaces the clean ones with the server's list. Never logs user ids, question ids or note texts.</summary>
public sealed partial class QuestionNoteSync(
    IOpoStudyApi api,
    OfflineDatabase database,
    IAuthService auth,
    ILogger<QuestionNoteSync> logger) : IQuestionNoteSync, IDisposable
{
    private const string QuestionNotFoundCode = "question.not_found";
    private const string LimitReachedCode = "question_note.limit_reached";

    private readonly SemaphoreSlim _lock = new(1, 1);

    public void Dispose() => _lock.Dispose();

    public async Task<bool> FlushAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (auth.UserId is not { } userId)
            {
                return false;
            }

            foreach (var note in await ListPendingAsync(userId, cancellationToken))
            {
                if (!await SendAsync(userId, note, cancellationToken))
                {
                    break;
                }
            }

            return await CountPendingAsync(userId, cancellationToken) > 0;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task PullAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (auth.UserId is not { } userId)
            {
                return;
            }

            IReadOnlyList<QuestionNoteResponse> notes;
            try
            {
                notes = await api.GetQuestionNotesAsync(cancellationToken);
            }
            catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
            {
                LogOffline();
                return;
            }
            catch (ApiException ex)
            {
                LogPullFailed((int)ex.StatusCode);
                return;
            }

            await ReplaceCleanAsync(userId, notes, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Sends one note. Returns whether the loop can go on with the next one.</summary>
    private async Task<bool> SendAsync(string userId, PendingNote note, CancellationToken cancellationToken)
    {
        IApiResponse<QuestionNoteResponse> response;
        try
        {
            response = await api.SaveQuestionNoteAsync(note.QuestionId, new SaveQuestionNoteRequest(note.Text, note.UpdatedAt), cancellationToken);
        }
        catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            LogOffline();
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Anything else (e.g. the token could not be refreshed) leaves the note pending for the next attempt.
            LogSendFailed(ex, ex.GetType().FullName);
            return false;
        }

        using (response)
        {
            // Without a status there was no answer to read: treated as a server failure, so the note stays pending.
            var status = response.StatusCode ?? HttpStatusCode.InternalServerError;
            if (response.IsSuccessStatusCode)
            {
                if (status == HttpStatusCode.NoContent)
                {
                    await DeleteIfUnchangedAsync(userId, note, cancellationToken);
                    return true;
                }

                if (response.Content is { } saved)
                {
                    await ApplyAsync(userId, note, saved, cancellationToken);
                    return true;
                }

                LogRetryLater((int)status);
                return false;
            }

            // Only answers that mean "this note will never be accepted" drop it. Anything else (a missing route because the
            // app is newer than the API, 405, 403, 5xx...) keeps the text pending: losing what the user wrote is worse than retrying.
            var code = response.Error is { } error ? ApiErrorMessages.ProblemCode(error) : null;
            var neverAccepted = status == HttpStatusCode.BadRequest
                || (status == HttpStatusCode.NotFound && code == QuestionNotFoundCode)
                || (status == HttpStatusCode.UnprocessableEntity && code == LimitReachedCode);
            if (!neverAccepted)
            {
                LogRetryLater((int)status);
                return false;
            }

            // The server will never accept this note (the question is gone, the limit is reached...): keeping it would only block the queue.
            LogDiscarded((int)status);
            await DeleteIfUnchangedAsync(userId, note, cancellationToken);
            return true;
        }
    }

    private async Task<IReadOnlyList<PendingNote>> ListPendingAsync(string userId, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT question_id, text, updated_at FROM question_notes WHERE user_id = $userId AND dirty = 1 ORDER BY updated_at";
        command.Parameters.AddWithValue("$userId", userId);
        var notes = new List<PendingNote>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var updatedAt = reader.GetString(2);
            notes.Add(new PendingNote(Guid.Parse(reader.GetString(0)), reader.IsDBNull(1) ? null : reader.GetString(1), SqliteValues.ToDate(updatedAt), updatedAt));
        }

        return notes;
    }

    private async Task<int> CountPendingAsync(string userId, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM question_notes WHERE user_id = $userId AND dirty = 1";
        command.Parameters.AddWithValue("$userId", userId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    /// <summary>Keeps what the server answered, unless the note was edited again while it was being sent.</summary>
    private async Task ApplyAsync(string userId, PendingNote sent, QuestionNoteResponse saved, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE question_notes
            SET exam_id = $examId, topic_id = $topicId, context_title = $contextTitle, statement = $statement,
                text = $text, updated_at = $updatedAt, dirty = 0
            WHERE user_id = $userId AND question_id = $questionId AND dirty = 1 AND updated_at = $sentAt AND text IS $sentText
            """;
        command.Parameters.AddWithValue("$examId", SqliteValues.ToText(saved.ExamId));
        command.Parameters.AddWithValue("$topicId", saved.TopicId is { } topic ? SqliteValues.ToText(topic) : DBNull.Value);
        command.Parameters.AddWithValue("$contextTitle", (object?)saved.ContextTitle ?? DBNull.Value);
        command.Parameters.AddWithValue("$statement", saved.Statement);
        command.Parameters.AddWithValue("$text", saved.Text);
        command.Parameters.AddWithValue("$updatedAt", SqliteValues.ToText(saved.UpdatedAt));
        AddSentParameters(command, userId, sent);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task DeleteIfUnchangedAsync(string userId, PendingNote sent, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM question_notes WHERE user_id = $userId AND question_id = $questionId AND dirty = 1 AND updated_at = $sentAt AND text IS $sentText";
        AddSentParameters(command, userId, sent);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddSentParameters(SqliteCommand command, string userId, PendingNote sent)
    {
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$questionId", SqliteValues.ToText(sent.QuestionId));
        command.Parameters.AddWithValue("$sentAt", sent.UpdatedAtText);
        command.Parameters.AddWithValue("$sentText", (object?)sent.Text ?? DBNull.Value);
    }

    /// <summary>Drops the clean notes of the user and inserts the server's, except the ones with a pending local edit.</summary>
    private async Task ReplaceCleanAsync(string userId, IReadOnlyList<QuestionNoteResponse> notes, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM question_notes WHERE user_id = $userId AND dirty = 0";
            delete.Parameters.AddWithValue("$userId", userId);
            await delete.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var note in notes)
        {
            await using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            // The primary key makes the ones that still have a pending local edit survive.
            insert.CommandText = """
                INSERT OR IGNORE INTO question_notes (user_id, question_id, exam_id, topic_id, context_title, statement, text, updated_at, dirty)
                VALUES ($userId, $questionId, $examId, $topicId, $contextTitle, $statement, $text, $updatedAt, 0)
                """;
            insert.Parameters.AddWithValue("$userId", userId);
            insert.Parameters.AddWithValue("$questionId", SqliteValues.ToText(note.QuestionId));
            insert.Parameters.AddWithValue("$examId", SqliteValues.ToText(note.ExamId));
            insert.Parameters.AddWithValue("$topicId", note.TopicId is { } topic ? SqliteValues.ToText(topic) : DBNull.Value);
            insert.Parameters.AddWithValue("$contextTitle", (object?)note.ContextTitle ?? DBNull.Value);
            insert.Parameters.AddWithValue("$statement", note.Statement);
            insert.Parameters.AddWithValue("$text", note.Text);
            insert.Parameters.AddWithValue("$updatedAt", SqliteValues.ToText(note.UpdatedAt));
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private sealed record PendingNote(Guid QuestionId, string? Text, DateTimeOffset UpdatedAt, string UpdatedAtText);

    [LoggerMessage(Level = LogLevel.Information, Message = "Notes sync postponed: no connection")]
    private partial void LogOffline();

    [LoggerMessage(Level = LogLevel.Information, Message = "Notes sync postponed: status {StatusCode}")]
    private partial void LogRetryLater(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Local note discarded: the server rejected it (status {StatusCode})")]
    private partial void LogDiscarded(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send a note ({ExceptionType})")]
    private partial void LogSendFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not pull the notes: status {StatusCode}")]
    private partial void LogPullFailed(int statusCode);
}
