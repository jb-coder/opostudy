using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql;

using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests;

/// <summary>Runs the ReplaceLeitnerWithFsrs migration (and its Down) against a database of its own.</summary>
public sealed class ReplaceLeitnerWithFsrsMigrationTests(PostgresFixture postgres)
{
    private const string PreviousMigration = "20261210125130_AddAnswerTimeSpent";
    private const string FsrsMigration = "20261210162916_ReplaceLeitnerWithFsrs";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Up_WithExistingSchedules_KeepsRowsAndFillsStabilityDifficultyAndLastReviewedOn()
    {
        var connectionString = await CreateDatabaseAsync();
        var userId = Guid.NewGuid();
        var rows = new[]
        {
            (Question: Guid.NewGuid(), Box: 0, DueOn: new DateOnly(2026, 3, 11)),
            (Question: Guid.NewGuid(), Box: 3, DueOn: new DateOnly(2026, 3, 18)),
            (Question: Guid.NewGuid(), Box: 6, DueOn: new DateOnly(2026, 5, 13)),
        };

        await MigrateAsync(connectionString, PreviousMigration);
        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync(Ct);
            await ExecuteAsync(
                connection,
                "INSERT INTO users (id, firebase_uid, time_zone, created_at, daily_goal, xp, xp_spent) VALUES (@id, @uid, 'Europe/Madrid', now(), 10, 0, 0)",
                ("id", userId),
                ("uid", $"uid-{userId:N}"));
            foreach (var row in rows)
            {
                await ExecuteAsync(
                    connection,
                    "INSERT INTO review_schedules (user_id, question_id, box, due_on, last_answered_at) VALUES (@user, @question, @box, @due, now())",
                    ("user", userId),
                    ("question", row.Question),
                    ("box", row.Box),
                    ("due", row.DueOn));
            }
        }

        await MigrateAsync(connectionString, FsrsMigration);

        var read = new Dictionary<Guid, (DateOnly DueOn, double Stability, double Difficulty, DateOnly LastReviewedOn)>();
        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand("SELECT question_id, due_on, stability, difficulty, last_reviewed_on FROM review_schedules", connection);
            await using var reader = await command.ExecuteReaderAsync(Ct);
            while (await reader.ReadAsync(Ct))
            {
                read[reader.GetGuid(0)] = (reader.GetFieldValue<DateOnly>(1), reader.GetDouble(2), reader.GetDouble(3), reader.GetFieldValue<DateOnly>(4));
            }

            await reader.CloseAsync();
            await using var retention = new NpgsqlCommand("SELECT desired_retention_percent FROM users WHERE id = @id", connection);
            retention.Parameters.AddWithValue("id", userId);
            ((int)(await retention.ExecuteScalarAsync(Ct))!).ShouldBe(90);
        }

        read.Count.ShouldBe(3);
        foreach (var row in rows)
        {
            var migrated = read[row.Question];
            var expectedStability = Math.Pow(2, row.Box);
            migrated.DueOn.ShouldBe(row.DueOn);
            migrated.Stability.ShouldBe(expectedStability, 1e-9);
            migrated.Difficulty.ShouldBe(row.Box == 0 ? 6.4133 : 2.1181, 1e-9);
            (migrated.DueOn.DayNumber - migrated.LastReviewedOn.DayNumber).ShouldBe((int)expectedStability);
        }
    }

    [Fact]
    public async Task Down_AfterUp_RestoresTheBoxFromTheStability()
    {
        var connectionString = await CreateDatabaseAsync();
        var userId = Guid.NewGuid();
        var question = Guid.NewGuid();

        await MigrateAsync(connectionString, PreviousMigration);
        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync(Ct);
            await ExecuteAsync(
                connection,
                "INSERT INTO users (id, firebase_uid, time_zone, created_at, daily_goal, xp, xp_spent) VALUES (@id, @uid, 'Europe/Madrid', now(), 10, 0, 0)",
                ("id", userId),
                ("uid", $"uid-{userId:N}"));
            await ExecuteAsync(
                connection,
                "INSERT INTO review_schedules (user_id, question_id, box, due_on, last_answered_at) VALUES (@user, @question, 4, '2026-03-20', now())",
                ("user", userId),
                ("question", question));
        }

        await MigrateAsync(connectionString, FsrsMigration);
        await MigrateAsync(connectionString, PreviousMigration);

        await using var check = new NpgsqlConnection(connectionString);
        await check.OpenAsync(Ct);
        await using var command = new NpgsqlCommand("SELECT box FROM review_schedules WHERE question_id = @q", check);
        command.Parameters.AddWithValue("q", question);
        ((int)(await command.ExecuteScalarAsync(Ct))!).ShouldBe(4);
    }

    private static async Task MigrateAsync(string connectionString, string target)
    {
        var builder = new DbContextOptionsBuilder<OpoStudyDbContext>().UseNpgsql(connectionString);
        OpoStudyDbContext.ApplyConventions(builder);
        await using var db = new OpoStudyDbContext(builder.Options);
        await db.GetService<IMigrator>().MigrateAsync(target, Ct);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(Ct);
    }

    /// <summary>Creates an empty database; foreign keys are not enforced there (replica role) because only the schedules matter.</summary>
    private async Task<string> CreateDatabaseAsync()
    {
        var name = $"fsrs_{Guid.NewGuid():N}";
        await using (var admin = new NpgsqlConnection(postgres.ConnectionString))
        {
            await admin.OpenAsync(Ct);
            await ExecuteAsync(admin, $"CREATE DATABASE {name}");
            await ExecuteAsync(admin, $"ALTER DATABASE {name} SET session_replication_role = replica");
        }

        return new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name, Pooling = false }.ConnectionString;
    }
}
