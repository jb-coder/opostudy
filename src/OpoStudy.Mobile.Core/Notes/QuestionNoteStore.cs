using System.Globalization;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;

namespace OpoStudy.Mobile.Core.Notes;

/// <summary>
/// SQL for <c>question_notes</c>. Always scoped by the current user (<see cref="IAuthService.UserId"/>).
/// A row with <c>text</c> <c>NULL</c> is a deletion still to send: it does not exist for the readers.
/// Never logs user ids or note texts.
/// </summary>
public sealed partial class QuestionNoteStore(
    OfflineDatabase database,
    IAuthService auth,
    TimeProvider time,
    IOfflineContentStore content,
    IQuestionNoteSync sync,
    ILogger<QuestionNoteStore> logger) : IQuestionNoteStore
{
    public event EventHandler<Guid>? Changed;

    public async Task<string?> GetAsync(Guid questionId, CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId)
        {
            return null;
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT text FROM question_notes WHERE user_id = $userId AND question_id = $questionId AND text IS NOT NULL";
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$questionId", SqliteValues.ToText(questionId));
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetManyAsync(IReadOnlyCollection<Guid> questionIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(questionIds);

        var notes = new Dictionary<Guid, string>();
        if (auth.UserId is not { } userId || questionIds.Count == 0)
        {
            return notes;
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var names = new List<string>(questionIds.Count);
        var index = 0;
        foreach (var id in questionIds.Distinct())
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"$q{index++}");
            names.Add(name);
            command.Parameters.AddWithValue(name, SqliteValues.ToText(id));
        }

        command.CommandText = $"SELECT question_id, text FROM question_notes WHERE user_id = $userId AND text IS NOT NULL AND question_id IN ({string.Join(',', names)})";
        command.Parameters.AddWithValue("$userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            notes[Guid.Parse(reader.GetString(0))] = reader.GetString(1);
        }

        return notes;
    }

    public async Task<IReadOnlyList<LocalQuestionNote>> ListAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId)
        {
            return [];
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT question_id, exam_id, topic_id, context_title, statement, text, updated_at
            FROM question_notes
            WHERE user_id = $userId AND exam_id = $examId AND text IS NOT NULL
            ORDER BY updated_at DESC
            """;
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$examId", SqliteValues.ToText(examId));
        var notes = new List<LocalQuestionNote>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            notes.Add(new LocalQuestionNote(
                Guid.Parse(reader.GetString(0)),
                Guid.Parse(reader.GetString(1)),
                reader.IsDBNull(2) ? null : Guid.Parse(reader.GetString(2)),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                SqliteValues.ToDate(reader.GetString(6))));
        }

        return notes;
    }

    public async Task<int> CountAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId)
        {
            return 0;
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM question_notes WHERE user_id = $userId AND exam_id = $examId AND text IS NOT NULL";
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$examId", SqliteValues.ToText(examId));
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    public async Task SaveAsync(QuestionNoteDraft draft, string? text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (auth.UserId is not { } userId)
        {
            return;
        }

        var trimmed = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (trimmed is { Length: > QuestionNoteTexts.MaxLength })
        {
            throw new QuestionNoteException(QuestionNoteTexts.TooLong);
        }

        var (topicId, contextTitle) = await CompleteAsync(draft, cancellationToken);
        var now = time.GetUtcNow();

        await using (var connection = await database.OpenAsync(cancellationToken))
        {
            await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
            var (exists, hasText) = await FindAsync(connection, transaction, userId, draft.QuestionId, cancellationToken);
            if (trimmed is null)
            {
                if (!exists)
                {
                    return;
                }
            }
            else if (!hasText && await CountAsync(connection, transaction, userId, cancellationToken) >= QuestionNoteTexts.MaxNotes)
            {
                throw new QuestionNoteException(QuestionNoteTexts.LimitReached);
            }

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO question_notes (user_id, question_id, exam_id, topic_id, context_title, statement, text, updated_at, dirty)
                VALUES ($userId, $questionId, $examId, $topicId, $contextTitle, $statement, $text, $updatedAt, 1)
                ON CONFLICT(user_id, question_id) DO UPDATE SET
                    exam_id = excluded.exam_id,
                    topic_id = COALESCE(excluded.topic_id, topic_id),
                    context_title = COALESCE(excluded.context_title, context_title),
                    statement = excluded.statement,
                    text = excluded.text,
                    updated_at = excluded.updated_at,
                    dirty = 1
                """;
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$questionId", SqliteValues.ToText(draft.QuestionId));
            command.Parameters.AddWithValue("$examId", SqliteValues.ToText(draft.ExamId));
            command.Parameters.AddWithValue("$topicId", topicId is { } topic ? SqliteValues.ToText(topic) : DBNull.Value);
            command.Parameters.AddWithValue("$contextTitle", (object?)contextTitle ?? DBNull.Value);
            command.Parameters.AddWithValue("$statement", draft.Statement);
            command.Parameters.AddWithValue("$text", (object?)trimmed ?? DBNull.Value);
            command.Parameters.AddWithValue("$updatedAt", SqliteValues.ToText(now));
            await command.ExecuteNonQueryAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        Changed?.Invoke(this, draft.QuestionId);
        _ = FlushInBackgroundAsync();
    }

    public async Task<int> PendingCountAsync(CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId)
        {
            return 0;
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM question_notes WHERE user_id = $userId AND dirty = 1";
        command.Parameters.AddWithValue("$userId", userId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    public async Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM question_notes WHERE user_id = $userId";
        command.Parameters.AddWithValue("$userId", userId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<(bool Exists, bool HasText)> FindAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string userId,
        Guid questionId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT text IS NOT NULL FROM question_notes WHERE user_id = $userId AND question_id = $questionId";
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$questionId", SqliteValues.ToText(questionId));
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null ? (false, false) : (true, Convert.ToInt32(value, CultureInfo.InvariantCulture) == 1);
    }

    private static async Task<int> CountAsync(SqliteConnection connection, SqliteTransaction transaction, string userId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM question_notes WHERE user_id = $userId AND text IS NOT NULL";
        command.Parameters.AddWithValue("$userId", userId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    /// <summary>The topic and its title from the offline copy of the exam when the draft does not bring them. A failure keeps what the draft has.</summary>
    private async Task<(Guid? TopicId, string? ContextTitle)> CompleteAsync(QuestionNoteDraft draft, CancellationToken cancellationToken)
    {
        if (draft.TopicId is not null && draft.ContextTitle is not null)
        {
            return (draft.TopicId, draft.ContextTitle);
        }

        try
        {
            var topic = (await content.GetAsync(draft.ExamId, cancellationToken))?
                .Topics.FirstOrDefault(t => t.Questions.Any(q => q.Id == draft.QuestionId));
            return topic is null
                ? (draft.TopicId, draft.ContextTitle)
                : (draft.TopicId ?? topic.Id, draft.ContextTitle ?? topic.Title);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCompleteFailed(ex, ex.GetType().FullName);
            return (draft.TopicId, draft.ContextTitle);
        }
    }

    /// <summary>Asks for a background send. It neither waits nor shows errors.</summary>
    private async Task FlushInBackgroundAsync()
    {
        try
        {
            await sync.FlushAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogFlushFailed(ex, ex.GetType().FullName);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not complete the topic of a note from the offline copy ({ExceptionType})")]
    private partial void LogCompleteFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send the notes in the background ({ExceptionType})")]
    private partial void LogFlushFailed(Exception exception, string? exceptionType);
}
