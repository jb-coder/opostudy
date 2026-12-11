using System.Text.Json;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Core.Offline;

/// <summary>
/// SQL for <c>saved_quiz_setups</c>. Always scoped by the current user (<see cref="IAuthService.UserId"/>).
/// Rules (name length, uniqueness per exam ignoring case, limit per exam) are enforced here.
/// </summary>
public sealed partial class SavedQuizSetupStore(
    OfflineDatabase database,
    IAuthService auth,
    TimeProvider time,
    ILogger<SavedQuizSetupStore> logger) : ISavedQuizSetupStore
{
    public async Task<IReadOnlyList<SavedQuizSetup>> ListAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId)
        {
            return [];
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, exam_id, name, topic_ids, filter, question_count, created_at, last_used_at
            FROM saved_quiz_setups
            WHERE user_id = $userId AND exam_id = $examId
            """;
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$examId", SqliteValues.ToText(examId));
        var setups = new List<SavedQuizSetup>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            try
            {
                setups.Add(Read(reader));
            }
            catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException or InvalidCastException)
            {
                LogRowDiscarded(ex, ex.GetType().FullName);
            }
        }

        return
        [
            .. setups
                .OrderByDescending(s => s.LastUsedAt.HasValue)
                .ThenByDescending(s => s.LastUsedAt)
                .ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    public async Task AddAsync(SavedQuizSetup setup, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var name = NormalizeName(setup.Name);
        var userId = RequireUser();

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var names = await NamesAsync(connection, transaction, userId, SqliteValues.ToText(setup.ExamId), null, cancellationToken);
        if (names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new SavedQuizSetupException(SavedQuizSetupException.DuplicateName);
        }

        if (names.Count >= SavedQuizSetupException.MaxPerExam)
        {
            throw new SavedQuizSetupException(SavedQuizSetupException.TooMany);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO saved_quiz_setups (id, user_id, exam_id, name, topic_ids, filter, question_count, created_at, last_used_at)
            VALUES ($id, $userId, $examId, $name, $topicIds, $filter, $questionCount, $createdAt, $lastUsedAt)
            """;
        command.Parameters.AddWithValue("$id", SqliteValues.ToText(setup.Id));
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$examId", SqliteValues.ToText(setup.ExamId));
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$topicIds", setup.TopicIds is null ? DBNull.Value : JsonSerializer.Serialize(setup.TopicIds));
        command.Parameters.AddWithValue("$filter", setup.Filter.ToString());
        command.Parameters.AddWithValue("$questionCount", setup.QuestionCount);
        command.Parameters.AddWithValue("$createdAt", SqliteValues.ToText(setup.CreatedAt));
        command.Parameters.AddWithValue("$lastUsedAt", setup.LastUsedAt is { } used ? SqliteValues.ToText(used) : DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default)
    {
        var trimmed = NormalizeName(name);
        var userId = RequireUser();

        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        string? exam;
        await using (var find = connection.CreateCommand())
        {
            find.Transaction = transaction;
            find.CommandText = "SELECT exam_id FROM saved_quiz_setups WHERE id = $id AND user_id = $userId";
            find.Parameters.AddWithValue("$id", SqliteValues.ToText(id));
            find.Parameters.AddWithValue("$userId", userId);
            exam = await find.ExecuteScalarAsync(cancellationToken) as string;
        }

        if (exam is null)
        {
            return;
        }

        var others = await NamesAsync(connection, transaction, userId, exam, SqliteValues.ToText(id), cancellationToken);
        if (others.Any(n => string.Equals(n, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            throw new SavedQuizSetupException(SavedQuizSetupException.DuplicateName);
        }

        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE saved_quiz_setups SET name = $name WHERE id = $id AND user_id = $userId",
            [("$name", trimmed), ("$id", SqliteValues.ToText(id)), ("$userId", userId)],
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        await using var connection = await database.OpenAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            null,
            "DELETE FROM saved_quiz_setups WHERE id = $id AND user_id = $userId",
            [("$id", SqliteValues.ToText(id)), ("$userId", userId)],
            cancellationToken);
    }

    public async Task MarkUsedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        await using var connection = await database.OpenAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            null,
            "UPDATE saved_quiz_setups SET last_used_at = $now WHERE id = $id AND user_id = $userId",
            [("$now", SqliteValues.ToText(time.GetUtcNow())), ("$id", SqliteValues.ToText(id)), ("$userId", userId)],
            cancellationToken);
    }

    public async Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, null, "DELETE FROM saved_quiz_setups WHERE user_id = $userId", [("$userId", userId)], cancellationToken);
    }

    private static string NormalizeName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        return trimmed.Length is < 1 or > SavedQuizSetupException.MaxNameLength
            ? throw new SavedQuizSetupException(SavedQuizSetupException.InvalidName)
            : trimmed;
    }

    private static SavedQuizSetup Read(SqliteDataReader reader)
    {
        var topicIds = reader.IsDBNull(3)
            ? null
            : (IReadOnlyList<Guid>?)(JsonSerializer.Deserialize<Guid[]>(reader.GetString(3)) ?? throw new JsonException("topic_ids is null"));
        var filterText = reader.GetString(4);
        if (!Enum.TryParse<CustomQuizFilterChoice>(filterText, ignoreCase: false, out var filter) || !Enum.IsDefined(filter))
        {
            throw new FormatException("Unknown filter.");
        }

        return new SavedQuizSetup(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            reader.GetString(2),
            topicIds,
            filter,
            reader.GetInt32(5),
            SqliteValues.ToDate(reader.GetString(6)),
            reader.IsDBNull(7) ? null : SqliteValues.ToDate(reader.GetString(7)));
    }

    private static async Task<List<string>> NamesAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string userId,
        string exam,
        string? exceptId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT name FROM saved_quiz_setups WHERE user_id = $userId AND exam_id = $examId AND ($exceptId IS NULL OR id <> $exceptId)";
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$examId", exam);
        command.Parameters.AddWithValue("$exceptId", (object?)exceptId ?? DBNull.Value);
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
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

    private string RequireUser() =>
        auth.UserId ?? throw new InvalidOperationException("There is no signed-in user.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "A saved quiz setup could not be read and was skipped ({ExceptionType})")]
    private partial void LogRowDiscarded(Exception exception, string? exceptionType);
}