using Microsoft.Data.Sqlite;

using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class OfflineDatabaseTests
{
    [Fact]
    public async Task OpenAsync_NewFile_CreatesSchemaV4()
    {
        using var temp = new TempDatabase();

        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        var tables = await ColumnAsync(connection, "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name");
        tables.ShouldBe(["daily_session_items", "daily_session_snapshots", "known_answered", "known_answered_snapshots", "known_mistake_snapshots", "known_mistakes", "local_quizzes", "offline_content", "pending_answers", "question_notes", "saved_quiz_setups"]);
    }

    [Fact]
    public async Task OpenAsync_VersionOneFile_UpgradesToV2KeepingItsData()
    {
        using var temp = new TempDatabase();
        await using (var old = new SqliteConnection($"Data Source={temp.Path}"))
        {
            await old.OpenAsync(TestContext.Current.CancellationToken);
            await ExecuteAsync(old, "CREATE TABLE offline_content (exam_id TEXT PRIMARY KEY, version TEXT NOT NULL, downloaded_at TEXT NOT NULL, payload TEXT NOT NULL)");
            await ExecuteAsync(old, "CREATE TABLE local_quizzes (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, exam_id TEXT NOT NULL, topic_id TEXT NULL, mode TEXT NOT NULL, title TEXT NOT NULL, started_at TEXT NOT NULL, question_ids TEXT NOT NULL, finished INTEGER NOT NULL DEFAULT 0)");
            await ExecuteAsync(old, "CREATE TABLE pending_answers (quiz_id TEXT NOT NULL REFERENCES local_quizzes(id) ON DELETE CASCADE, question_id TEXT NOT NULL, option_id TEXT NOT NULL, answered_at TEXT NOT NULL, is_correct INTEGER NOT NULL, synced INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (quiz_id, question_id))");
            await ExecuteAsync(old, "INSERT INTO offline_content VALUES ('e', 'v', 'now', '{}')");
            await ExecuteAsync(old, "INSERT INTO local_quizzes VALUES ('q', 'u', 'e', NULL, 'Random', 't', 'now', '[]', 0)");
            await ExecuteAsync(old, "PRAGMA user_version = 1");
        }

        SqliteConnection.ClearAllPools();
        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM offline_content")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM local_quizzes")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM known_mistakes")).ShouldBe(0L);
    }

    [Fact]
    public async Task OpenAsync_VersionThreeFile_UpgradesToV4KeepingItsData()
    {
        using var temp = new TempDatabase();
        await using (var old = new SqliteConnection($"Data Source={temp.Path}"))
        {
            await old.OpenAsync(TestContext.Current.CancellationToken);
            await ExecuteAsync(old, "CREATE TABLE offline_content (exam_id TEXT PRIMARY KEY, version TEXT NOT NULL, downloaded_at TEXT NOT NULL, payload TEXT NOT NULL)");
            await ExecuteAsync(old, "CREATE TABLE local_quizzes (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, exam_id TEXT NOT NULL, topic_id TEXT NULL, mode TEXT NOT NULL, title TEXT NOT NULL, started_at TEXT NOT NULL, question_ids TEXT NOT NULL, finished INTEGER NOT NULL DEFAULT 0)");
            await ExecuteAsync(old, "CREATE TABLE pending_answers (quiz_id TEXT NOT NULL REFERENCES local_quizzes(id) ON DELETE CASCADE, question_id TEXT NOT NULL, option_id TEXT NOT NULL, answered_at TEXT NOT NULL, is_correct INTEGER NOT NULL, synced INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (quiz_id, question_id))");
            await ExecuteAsync(old, "CREATE TABLE known_mistake_snapshots (user_id TEXT NOT NULL, exam_id TEXT NOT NULL, fetched_at TEXT NOT NULL, PRIMARY KEY (user_id, exam_id))");
            await ExecuteAsync(old, "CREATE TABLE known_mistakes (user_id TEXT NOT NULL, exam_id TEXT NOT NULL, question_id TEXT NOT NULL, topic_id TEXT NOT NULL, PRIMARY KEY (user_id, exam_id, question_id))");
            await ExecuteAsync(old, "CREATE TABLE known_answered_snapshots (user_id TEXT NOT NULL, exam_id TEXT NOT NULL, fetched_at TEXT NOT NULL, PRIMARY KEY (user_id, exam_id))");
            await ExecuteAsync(old, "CREATE TABLE known_answered (user_id TEXT NOT NULL, exam_id TEXT NOT NULL, question_id TEXT NOT NULL, PRIMARY KEY (user_id, exam_id, question_id))");
            await ExecuteAsync(old, "INSERT INTO offline_content VALUES ('e', 'v', 'now', '{}')");
            await ExecuteAsync(old, "INSERT INTO known_mistakes VALUES ('u', 'e', 'q', 't')");
            await ExecuteAsync(old, "INSERT INTO known_answered VALUES ('u', 'e', 'q')");
            await ExecuteAsync(old, "PRAGMA user_version = 3");
        }

        SqliteConnection.ClearAllPools();
        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM offline_content")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM known_mistakes")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM known_answered")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM daily_session_snapshots")).ShouldBe(0L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM daily_session_items")).ShouldBe(0L);
    }

    [Fact]
    public async Task OpenAsync_EveryConnection_HasForeignKeysEnabled()
    {
        using var temp = new TempDatabase();

        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA foreign_keys")).ShouldBe(1L);
    }

    [Fact]
    public async Task OpenAsync_ReopenedExistingFile_KeepsDataAndVersion()
    {
        using var temp = new TempDatabase();
        await using (var first = await temp.Database.OpenAsync(TestContext.Current.CancellationToken))
        {
            await using var insert = first.CreateCommand();
            insert.CommandText = "INSERT INTO offline_content VALUES ('e', 'v', 'now', '{}')";
            await insert.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        using var reopened = new OfflineDatabase(new OfflineDatabaseOptions(temp.Path));
        await using var connection = await reopened.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM offline_content")).ShouldBe(1L);
    }

    [Fact]
    public async Task OpenAsync_DeletingAQuiz_CascadesToItsAnswers()
    {
        using var temp = new TempDatabase();
        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);
        await ExecuteAsync(connection, "INSERT INTO local_quizzes VALUES ('q', 'u', 'e', NULL, 'Random', 't', 'now', '[]', 0)");
        await ExecuteAsync(connection, "INSERT INTO pending_answers VALUES ('q', 'a', 'b', 'now', 1, 0, NULL, NULL)");

        await ExecuteAsync(connection, "DELETE FROM local_quizzes");

        (await ScalarAsync(connection, "SELECT COUNT(*) FROM pending_answers")).ShouldBe(0L);
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<string>> ColumnAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    [Fact]
    public async Task OpenAsync_VersionFourFile_AddsConfidenceAndTimeColumnsKeepingAnswers()
    {
        using var temp = new TempDatabase();
        await using (var old = new SqliteConnection($"Data Source={temp.Path}"))
        {
            await old.OpenAsync(TestContext.Current.CancellationToken);
            await ExecuteAsync(old, "CREATE TABLE local_quizzes (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, exam_id TEXT NOT NULL, topic_id TEXT NULL, mode TEXT NOT NULL, title TEXT NOT NULL, started_at TEXT NOT NULL, question_ids TEXT NOT NULL, finished INTEGER NOT NULL DEFAULT 0)");
            await ExecuteAsync(old, "CREATE TABLE pending_answers (quiz_id TEXT NOT NULL REFERENCES local_quizzes(id) ON DELETE CASCADE, question_id TEXT NOT NULL, option_id TEXT NOT NULL, answered_at TEXT NOT NULL, is_correct INTEGER NOT NULL, synced INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (quiz_id, question_id))");
            await ExecuteAsync(old, "INSERT INTO local_quizzes VALUES ('q', 'u', 'e', NULL, 'Random', 't', 'now', '[]', 0)");
            await ExecuteAsync(old, "INSERT INTO pending_answers VALUES ('q', 'a', 'b', 'now', 1, 0)");
            await ExecuteAsync(old, "PRAGMA user_version = 4");
        }

        SqliteConnection.ClearAllPools();
        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM pending_answers WHERE confidence IS NULL AND time_spent_ms IS NULL")).ShouldBe(1L);
    }

    [Fact]
    public async Task OpenAsync_VersionFiveFile_AddsTimeSpentColumnKeepingAnswers()
    {
        using var temp = new TempDatabase();
        await using (var old = new SqliteConnection($"Data Source={temp.Path}"))
        {
            await old.OpenAsync(TestContext.Current.CancellationToken);
            await ExecuteAsync(old, "CREATE TABLE local_quizzes (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, exam_id TEXT NOT NULL, topic_id TEXT NULL, mode TEXT NOT NULL, title TEXT NOT NULL, started_at TEXT NOT NULL, question_ids TEXT NOT NULL, finished INTEGER NOT NULL DEFAULT 0)");
            await ExecuteAsync(old, "CREATE TABLE pending_answers (quiz_id TEXT NOT NULL REFERENCES local_quizzes(id) ON DELETE CASCADE, question_id TEXT NOT NULL, option_id TEXT NOT NULL, answered_at TEXT NOT NULL, is_correct INTEGER NOT NULL, synced INTEGER NOT NULL DEFAULT 0, confidence TEXT NULL, PRIMARY KEY (quiz_id, question_id))");
            await ExecuteAsync(old, "INSERT INTO local_quizzes VALUES ('q', 'u', 'e', NULL, 'Random', 't', 'now', '[]', 0)");
            await ExecuteAsync(old, "INSERT INTO pending_answers VALUES ('q', 'a', 'b', 'now', 1, 0, 'Sure')");
            await ExecuteAsync(old, "PRAGMA user_version = 5");
        }

        SqliteConnection.ClearAllPools();
        await using var connection = await temp.Database.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM pending_answers WHERE confidence = 'Sure' AND time_spent_ms IS NULL")).ShouldBe(1L);
    }

    [Fact]
    public async Task OpenAsync_VersionSevenFile_UpgradesToV8KeepingItsDataAndAddingQuestionNotes()
    {
        using var temp = new TempDatabase();
        await using (var first = await temp.Database.OpenAsync(TestContext.Current.CancellationToken))
        {
            await ExecuteAsync(first, "DROP TABLE question_notes");
            await ExecuteAsync(first, "INSERT INTO saved_quiz_setups VALUES ('s', 'u', 'e', 'Todo', NULL, 'All', 20, 'now', NULL)");
            await ExecuteAsync(first, "PRAGMA user_version = 7");
        }

        SqliteConnection.ClearAllPools();
        using var reopened = new OfflineDatabase(new OfflineDatabaseOptions(temp.Path));
        await using var connection = await reopened.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM saved_quiz_setups")).ShouldBe(1L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM question_notes")).ShouldBe(0L);
    }

    [Fact]
    public async Task OpenAsync_VersionEightFileOpenedAgain_IsIdempotentAndKeepsTheNotes()
    {
        using var temp = new TempDatabase();
        await using (var first = await temp.Database.OpenAsync(TestContext.Current.CancellationToken))
        {
            await ExecuteAsync(first, "INSERT INTO question_notes VALUES ('u', 'q', 'e', NULL, NULL, 's', 'nota', 'now', 0)");
        }

        SqliteConnection.ClearAllPools();
        using var reopened = new OfflineDatabase(new OfflineDatabaseOptions(temp.Path));
        await using var connection = await reopened.OpenAsync(TestContext.Current.CancellationToken);

        (await ScalarAsync(connection, "PRAGMA user_version")).ShouldBe(8L);
        (await ScalarAsync(connection, "SELECT COUNT(*) FROM question_notes")).ShouldBe(1L);
    }
}
