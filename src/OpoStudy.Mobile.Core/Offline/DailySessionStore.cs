using Microsoft.Data.Sqlite;

using OpoStudy.Contracts.DailySessions;

namespace OpoStudy.Mobile.Core.Offline;

/// <summary>The app's copy of the last "Estudiar hoy" session the server prepared. <paramref name="Items"/> are in quiz order.</summary>
public sealed record StoredDailySession(
    int Size,
    DateTimeOffset FetchedAt,
    IReadOnlyList<DailySessionItemResponse> Items);

/// <summary>
/// SQL for <c>daily_session_snapshots</c> and <c>daily_session_items</c>: the last session preview the server reported,
/// from which the app builds the session offline. A snapshot row means there is a copy, even with no items. Always scoped by user.
/// </summary>
public sealed class DailySessionStore(OfflineDatabase database)
{
    /// <summary>Replaces the copy of the exam (snapshot and items) in one transaction.</summary>
    public async Task ReplaceAsync(
        string userId,
        Guid examId,
        int size,
        IReadOnlyList<DailySessionItemResponse> items,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);

        await ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM daily_session_items WHERE user_id = $userId AND exam_id = $examId",
            [("$userId", userId), ("$examId", exam)],
            cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            "INSERT OR REPLACE INTO daily_session_snapshots (user_id, exam_id, size, fetched_at) VALUES ($userId, $examId, $size, $fetchedAt)",
            [("$userId", userId), ("$examId", exam), ("$size", size), ("$fetchedAt", SqliteValues.ToText(fetchedAt))],
            cancellationToken);
        var position = 0;
        foreach (var item in items)
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT OR IGNORE INTO daily_session_items (user_id, exam_id, position, question_id, topic_id, source)
                VALUES ($userId, $examId, $position, $questionId, $topicId, $source)
                """,
                [
                    ("$userId", userId),
                    ("$examId", exam),
                    ("$position", position++),
                    ("$questionId", SqliteValues.ToText(item.QuestionId)),
                    ("$topicId", SqliteValues.ToText(item.TopicId)),
                    ("$source", item.Source),
                ],
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>The copy, or <c>null</c> when no session of that exam was ever saved.</summary>
    public async Task<StoredDailySession?> GetAsync(string userId, Guid examId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);
        int size;
        DateTimeOffset fetchedAt;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT size, fetched_at FROM daily_session_snapshots WHERE user_id = $userId AND exam_id = $examId";
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", exam);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            size = reader.GetInt32(0);
            fetchedAt = SqliteValues.ToDate(reader.GetString(1));
        }

        var items = new List<DailySessionItemResponse>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT question_id, topic_id, source FROM daily_session_items
                WHERE user_id = $userId AND exam_id = $examId ORDER BY position
                """;
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", exam);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(new DailySessionItemResponse(Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)), reader.GetString(2)));
            }
        }

        return new StoredDailySession(size, fetchedAt, items);
    }

    /// <summary>Removes an answered question from the copy so it is not repeated. Does nothing without a copy.</summary>
    public async Task RemoveQuestionAsync(string userId, Guid examId, Guid questionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM daily_session_items WHERE user_id = $userId AND exam_id = $examId AND question_id = $questionId",
            [("$userId", userId), ("$examId", SqliteValues.ToText(examId)), ("$questionId", SqliteValues.ToText(questionId))],
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Deletes the copies of the user, for every exam.</summary>
    public async Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM daily_session_items WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM daily_session_snapshots WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        (string Name, object Value)[] parameters,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
