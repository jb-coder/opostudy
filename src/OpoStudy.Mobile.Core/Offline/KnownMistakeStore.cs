using Microsoft.Data.Sqlite;

using OpoStudy.Contracts.Quizzes;

namespace OpoStudy.Mobile.Core.Offline;

/// <summary>The app's copy of the mistakes of a user in an exam. <paramref name="TopicByQuestion"/> maps each mistake to its topic.</summary>
public sealed record KnownMistakes(DateTimeOffset FetchedAt, IReadOnlyDictionary<Guid, Guid> TopicByQuestion);

/// <summary>
/// SQL for <c>known_mistake_snapshots</c> and <c>known_mistakes</c>: the last mistakes the server reported, kept up to date
/// with the answers given afterwards. A snapshot row means there is a copy, even with no mistakes. Always scoped by user.
/// It also keeps, with the same pattern, the copy of the answered questions (<c>known_answered_snapshots</c> and <c>known_answered</c>).
/// </summary>
public sealed class KnownMistakeStore(OfflineDatabase database)
{
    /// <summary>
    /// Replaces the copy with the server's and re-applies the answers not yet synced of the user's local quizzes of the exam,
    /// oldest first, so a copy that does not know them yet does not lose them.
    /// </summary>
    /// <param name="topicByQuestion">Topic of each question, to re-apply incorrect answers; the quiz's topic is the fallback.</param>
    public async Task ReplaceAsync(
        string userId,
        Guid examId,
        MistakeSummaryResponse summary,
        DateTimeOffset fetchedAt,
        IReadOnlyDictionary<Guid, Guid>? topicByQuestion = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(summary);

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);

        await ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM known_mistakes WHERE user_id = $userId AND exam_id = $examId",
            [("$userId", userId), ("$examId", exam)],
            cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            "INSERT OR REPLACE INTO known_mistake_snapshots (user_id, exam_id, fetched_at) VALUES ($userId, $examId, $fetchedAt)",
            [("$userId", userId), ("$examId", exam), ("$fetchedAt", SqliteValues.ToText(fetchedAt))],
            cancellationToken);
        foreach (var topic in summary.Topics)
        {
            foreach (var questionId in topic.QuestionIds)
            {
                await InsertAsync(connection, transaction, userId, exam, questionId, topic.TopicId, cancellationToken);
            }
        }

        var unsynced = new List<(Guid QuestionId, Guid? QuizTopic, bool IsCorrect)>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT p.question_id, q.topic_id, p.is_correct FROM pending_answers p
                JOIN local_quizzes q ON q.id = p.quiz_id
                WHERE q.user_id = $userId AND q.exam_id = $examId AND p.synced = 0
                ORDER BY p.answered_at, p.rowid
                """;
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", exam);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                unsynced.Add((
                    Guid.Parse(reader.GetString(0)),
                    reader.IsDBNull(1) ? null : Guid.Parse(reader.GetString(1)),
                    reader.GetInt32(2) != 0));
            }
        }

        foreach (var (questionId, quizTopic, isCorrect) in unsynced)
        {
            if (isCorrect)
            {
                await DeleteAsync(connection, transaction, userId, exam, questionId, cancellationToken);
            }
            else if ((topicByQuestion is not null && topicByQuestion.TryGetValue(questionId, out var topic) ? topic : quizTopic) is { } topicId)
            {
                await InsertAsync(connection, transaction, userId, exam, questionId, topicId, cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>The copy, or <c>null</c> when the mistakes of that exam were never loaded.</summary>
    public async Task<KnownMistakes?> GetAsync(string userId, Guid examId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        DateTimeOffset fetchedAt;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT fetched_at FROM known_mistake_snapshots WHERE user_id = $userId AND exam_id = $examId";
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", SqliteValues.ToText(examId));
            if (await command.ExecuteScalarAsync(cancellationToken) is not string text)
            {
                return null;
            }

            fetchedAt = SqliteValues.ToDate(text);
        }

        var mistakes = new Dictionary<Guid, Guid>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT question_id, topic_id FROM known_mistakes WHERE user_id = $userId AND exam_id = $examId";
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", SqliteValues.ToText(examId));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                mistakes[Guid.Parse(reader.GetString(0))] = Guid.Parse(reader.GetString(1));
            }
        }

        return new KnownMistakes(fetchedAt, mistakes);
    }

    /// <summary>Applies an answer to the copy: correct removes the mistake, incorrect adds it. Does nothing without a copy.</summary>
    public async Task ApplyAnswerAsync(
        string userId,
        Guid examId,
        Guid questionId,
        Guid? topicId,
        bool isCorrect,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT 1 FROM known_mistake_snapshots WHERE user_id = $userId AND exam_id = $examId";
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", exam);
            if (await command.ExecuteScalarAsync(cancellationToken) is null)
            {
                return;
            }
        }

        if (isCorrect)
        {
            await DeleteAsync(connection, transaction, userId, exam, questionId, cancellationToken);
        }
        else if (topicId is { } topic)
        {
            await InsertAsync(connection, transaction, userId, exam, questionId, topic, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Deletes the copies of the user, for every exam.</summary>
    public async Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM known_mistakes WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM known_mistake_snapshots WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM known_answered WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM known_answered_snapshots WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Replaces the copy of the questions the user has answered in the exam with the server's.</summary>
    public async Task ReplaceAnsweredAsync(
        string userId,
        Guid examId,
        IReadOnlyCollection<Guid> questionIds,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(questionIds);

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);
        await ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM known_answered WHERE user_id = $userId AND exam_id = $examId",
            [("$userId", userId), ("$examId", exam)],
            cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            "INSERT OR REPLACE INTO known_answered_snapshots (user_id, exam_id, fetched_at) VALUES ($userId, $examId, $fetchedAt)",
            [("$userId", userId), ("$examId", exam), ("$fetchedAt", SqliteValues.ToText(fetchedAt))],
            cancellationToken);
        foreach (var questionId in questionIds)
        {
            await InsertAnsweredAsync(connection, transaction, userId, exam, questionId, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// The questions answered: the copy of the server plus the answers of the user's local quizzes (synced or not).
    /// <c>null</c> when the answered questions of that exam were never loaded.
    /// </summary>
    public async Task<HashSet<Guid>?> GetAnsweredAsync(string userId, Guid examId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT 1 FROM known_answered_snapshots WHERE user_id = $userId AND exam_id = $examId";
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$examId", exam);
            if (await command.ExecuteScalarAsync(cancellationToken) is null)
            {
                return null;
            }
        }

        var answered = new HashSet<Guid>();
        await using var read = connection.CreateCommand();
        read.CommandText = """
            SELECT question_id FROM known_answered WHERE user_id = $userId AND exam_id = $examId
            UNION
            SELECT p.question_id FROM pending_answers p
            JOIN local_quizzes q ON q.id = p.quiz_id
            WHERE q.user_id = $userId AND q.exam_id = $examId
            """;
        read.Parameters.AddWithValue("$userId", userId);
        read.Parameters.AddWithValue("$examId", exam);
        await using var reader = await read.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            answered.Add(Guid.Parse(reader.GetString(0)));
        }

        return answered;
    }

    /// <summary>Adds an answered question to the copy. Does nothing without a copy.</summary>
    public async Task AddAnsweredAsync(string userId, Guid examId, Guid questionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var exam = SqliteValues.ToText(examId);
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT OR IGNORE INTO known_answered (user_id, exam_id, question_id)
            SELECT $userId, $examId, $questionId
            WHERE EXISTS (SELECT 1 FROM known_answered_snapshots WHERE user_id = $userId AND exam_id = $examId)
            """,
            [("$userId", userId), ("$examId", exam), ("$questionId", SqliteValues.ToText(questionId))],
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static Task InsertAnsweredAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string userId,
        string exam,
        Guid questionId,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            "INSERT OR IGNORE INTO known_answered (user_id, exam_id, question_id) VALUES ($userId, $examId, $questionId)",
            [("$userId", userId), ("$examId", exam), ("$questionId", SqliteValues.ToText(questionId))],
            cancellationToken);

    private static Task InsertAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string userId,
        string exam,
        Guid questionId,
        Guid topicId,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            "INSERT OR IGNORE INTO known_mistakes (user_id, exam_id, question_id, topic_id) VALUES ($userId, $examId, $questionId, $topicId)",
            [("$userId", userId), ("$examId", exam), ("$questionId", SqliteValues.ToText(questionId)), ("$topicId", SqliteValues.ToText(topicId))],
            cancellationToken);

    private static Task DeleteAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string userId,
        string exam,
        Guid questionId,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM known_mistakes WHERE user_id = $userId AND exam_id = $examId AND question_id = $questionId",
            [("$userId", userId), ("$examId", exam), ("$questionId", SqliteValues.ToText(questionId))],
            cancellationToken);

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