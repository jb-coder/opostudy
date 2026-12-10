using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.LegalChanges;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.LegalChanges;

/// <summary>
/// Each test gets its own database: the checker reads every question with a BOE link, so questions of other tests would
/// add norms to its queue. The BOE API is a fake handler; no test reaches the Internet.
/// </summary>
public sealed class LegalChangeCheckerTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset BoeUpdate = new(2026, 11, 19, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly OldDate = new(2015, 10, 2);
    private static readonly DateOnly ChangeDate = new(2026, 12, 1);

    private readonly string _databaseName = $"legal_{Guid.NewGuid():N}";
    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeBoeHandler _boe = new();
    private string _connectionString = string.Empty;
    private Guid _topicId;
    private int _counter;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using (var admin = new NpgsqlConnection(postgres.ConnectionString))
        {
            await admin.OpenAsync(Ct);
            await using var create = new NpgsqlCommand($"CREATE DATABASE {_databaseName}", admin);
            await create.ExecuteNonQueryAsync(Ct);
        }

        _connectionString = new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = _databaseName, Pooling = false }.ConnectionString;
        await using var db = CreateContext();
        await db.Database.MigrateAsync(Ct);

        var exam = Exam.Create("legal-exam", "Programador", "Diputación de Málaga", "C1");
        var topic = Topic.Create(exam.Id, "topic-1", 1, "Constitución", "Bloque I");
        _topicId = topic.Id;
        db.Exams.Add(exam);
        db.Topics.Add(topic);
        await db.SaveChangesAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await using var admin = new NpgsqlConnection(postgres.ConnectionString);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_databaseName} WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }

    private OpoStudyDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<OpoStudyDbContext>().UseNpgsql(_connectionString);
        OpoStudyDbContext.ApplyConventions(builder);
        return new OpoStudyDbContext(builder.Options);
    }

    private async Task<Guid> SeedQuestionAsync(string? sourceUrl, bool active = true, DateOnly? verifiedOn = null)
    {
        await using var db = CreateContext();
        var question = Question.Create(
            _topicId, $"legal/{++_counter:0000}", "Statement?", "Explanation", "CE art. 1",
            [new("A", true), new("B", false)], sourceUrl, verifiedOn);
        if (!active)
        {
            question.Deactivate();
        }

        db.Questions.Add(question);
        await db.SaveChangesAsync(Ct);
        return question.Id;
    }

    private static string BoeUrl(string normId, string? anchor = null) =>
        $"https://www.boe.es/buscar/act.php?id={normId}{(anchor is null ? string.Empty : "#" + anchor)}";

    private async Task<LegalChangeRunResult> RunAsync(Action<LegalChangesOptions>? configure = null, ILogger<LegalChangeChecker>? logger = null)
    {
        var options = new LegalChangesOptions { RequestDelay = TimeSpan.Zero };
        configure?.Invoke(options);
        await using var db = CreateContext();
        using var http = new HttpClient(_boe) { BaseAddress = BoeLegislationClient.BaseAddress };
        var checker = new LegalChangeChecker(
            db, new BoeLegislationClient(http), _time, Options.Create(options), logger ?? NullLogger<LegalChangeChecker>.Instance);
        return await checker.RunAsync(Ct);
    }

    private sealed class CollectingLogger : ILogger<LegalChangeChecker>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }

    private async Task<DateOnly?> ChangedOnAsync(Guid questionId)
    {
        await using var db = CreateContext();
        return await db.Questions.Where(q => q.Id == questionId).Select(q => q.SourceChangedOn).SingleAsync(Ct);
    }

    private async Task<DateTimeOffset?> CheckedAtAsync(string normId)
    {
        await using var db = CreateContext();
        return await db.LegalNorms.Where(n => n.Id == normId).Select(n => n.CheckedAt).SingleOrDefaultAsync(Ct);
    }

    private FakeBoeHandler Norm(string normId, DateTimeOffset updatedAt, DateOnly a1, DateOnly a2) =>
        _boe.SetNorm(normId, updatedAt, ("a1", a1), ("a2", a2));

    [Fact]
    public async Task RunAsync_FirstRun_StoresBaselineWithoutMarks()
    {
        const string norm = "BOE-A-2015-10565";
        var anchored = await SeedQuestionAsync(BoeUrl(norm, "a1"));
        var plain = await SeedQuestionAsync(BoeUrl(norm));
        Norm(norm, BoeUpdate, OldDate, OldDate);

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(1, 2, 0));
        (await ChangedOnAsync(anchored)).ShouldBeNull();
        (await ChangedOnAsync(plain)).ShouldBeNull();
        await using var db = CreateContext();
        var stored = await db.LegalNorms.Include(n => n.Blocks).SingleAsync(n => n.Id == norm, Ct);
        stored.Blocks.Count.ShouldBe(2);
        stored.UpdatedAt.ShouldBe(BoeUpdate);
        stored.CheckedAt.ShouldBe(Start);
    }

    [Fact]
    public async Task RunAsync_BlockChanged_MarksAnchoredAndUnanchoredQuestionsOnly()
    {
        const string norm = "BOE-A-2015-10565";
        var changed = await SeedQuestionAsync(BoeUrl(norm, "a1"));
        var other = await SeedQuestionAsync(BoeUrl(norm, "a2"));
        var plain = await SeedQuestionAsync(BoeUrl(norm));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));
        Norm(norm, BoeUpdate.AddDays(10), ChangeDate, OldDate);

        var result = await RunAsync();

        result.QuestionsMarked.ShouldBe(2);
        (await ChangedOnAsync(changed)).ShouldBe(ChangeDate);
        (await ChangedOnAsync(other)).ShouldBeNull();
        (await ChangedOnAsync(plain)).ShouldBe(ChangeDate);
    }

    [Fact]
    public async Task RunAsync_UnanchoredQuestion_GetsTheLatestChangeDate()
    {
        const string norm = "BOE-A-2015-10565";
        var plain = await SeedQuestionAsync(BoeUrl(norm));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));
        Norm(norm, BoeUpdate.AddDays(10), new DateOnly(2026, 11, 20), ChangeDate);

        await RunAsync();

        (await ChangedOnAsync(plain)).ShouldBe(ChangeDate);
    }

    [Fact]
    public async Task RunAsync_ChangeNotAfterVerifiedOn_DoesNotMark()
    {
        const string norm = "BOE-A-2015-10565";
        var verified = await SeedQuestionAsync(BoeUrl(norm, "a1"), verifiedOn: ChangeDate);
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));
        Norm(norm, BoeUpdate.AddDays(10), ChangeDate, OldDate);

        await RunAsync();

        (await ChangedOnAsync(verified)).ShouldBeNull();
    }

    [Fact]
    public async Task RunAsync_SecondChangeWithOlderDate_KeepsNewestMark()
    {
        const string norm = "BOE-A-2015-10565";
        var question = await SeedQuestionAsync(BoeUrl(norm, "a1"));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));
        Norm(norm, BoeUpdate.AddDays(10), ChangeDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));
        Norm(norm, BoeUpdate.AddDays(20), new DateOnly(2026, 12, 5), OldDate);

        await RunAsync();

        (await ChangedOnAsync(question)).ShouldBe(new DateOnly(2026, 12, 5));
    }

    [Fact]
    public async Task RunAsync_MetadataUnchanged_DoesNotRequestIndex()
    {
        const string norm = "BOE-A-2015-10565";
        await SeedQuestionAsync(BoeUrl(norm, "a1"));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _time.Advance(TimeSpan.FromHours(24));

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(1, 1, 0));
        _boe.MetadataRequests(norm).ShouldBe(2);
        _boe.IndexRequests(norm).ShouldBe(1);
        (await CheckedAtAsync(norm)).ShouldBe(Start.AddHours(24));
    }

    [Fact]
    public async Task RunAsync_RequestLimit_StopsAndContinuesWithTheRestNextRun()
    {
        string[] norms = ["BOE-A-2015-1", "BOE-A-2015-2", "BOE-A-2015-3"];
        foreach (var norm in norms)
        {
            await SeedQuestionAsync(BoeUrl(norm, "a1"));
            Norm(norm, BoeUpdate, OldDate, OldDate);
        }

        var first = await RunAsync(o => o.MaxRequestsPerRun = 4);

        first.ShouldBe(new LegalChangeRunResult(2, 4, 0));
        _boe.Requests.Count.ShouldBe(4);

        _boe.Requests.Clear();
        var second = await RunAsync(o => o.MaxRequestsPerRun = 4);

        // The two norms checked in the first run are too recent; only the pending one is requested.
        second.ShouldBe(new LegalChangeRunResult(1, 2, 0));
        _boe.Requests.ShouldBe(["BOE-A-2015-3/metadatos", "BOE-A-2015-3/texto/indice"]);
    }

    [Fact]
    public async Task RunAsync_NormCheckedRecently_IsNotRequested()
    {
        const string norm = "BOE-A-2015-10565";
        await SeedQuestionAsync(BoeUrl(norm, "a1"));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        await RunAsync();
        _boe.Requests.Clear();
        _time.Advance(TimeSpan.FromHours(19));

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(0, 0, 0));
        _boe.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_ServerError_ContinuesWithOtherNormsAndKeepsCheckedAt()
    {
        const string broken = "BOE-A-2015-1";
        const string healthy = "BOE-A-2015-2";
        await SeedQuestionAsync(BoeUrl(broken, "a1"));
        await SeedQuestionAsync(BoeUrl(healthy, "a1"));
        _boe.SetStatus(broken, HttpStatusCode.InternalServerError);
        Norm(healthy, BoeUpdate, OldDate, OldDate);

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(1, 3, 0));
        (await CheckedAtAsync(broken)).ShouldBeNull();
        (await CheckedAtAsync(healthy)).ShouldBe(Start);

        // The broken norm is retried in the next run.
        _boe.Requests.Clear();
        await RunAsync();
        _boe.MetadataRequests(broken).ShouldBe(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task RunAsync_ThrottlingStatus_StopsTheRun(HttpStatusCode status)
    {
        await SeedQuestionAsync(BoeUrl("BOE-A-2015-1", "a1"));
        await SeedQuestionAsync(BoeUrl("BOE-A-2015-2", "a1"));
        _boe.SetStatus("BOE-A-2015-1", status);
        Norm("BOE-A-2015-2", BoeUpdate, OldDate, OldDate);

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(0, 1, 0));
        _boe.Requests.ShouldBe(["BOE-A-2015-1/metadatos"]);
    }

    [Fact]
    public async Task RunAsync_EurLexInactiveAndUnlinkedQuestions_NeverCallsTheApi()
    {
        await SeedQuestionAsync("https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679");
        await SeedQuestionAsync(null);
        await SeedQuestionAsync(BoeUrl("BOE-A-2015-10565", "a1"), active: false);

        var result = await RunAsync();

        result.ShouldBe(new LegalChangeRunResult(0, 0, 0));
        _boe.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_OverLongBlockIdInOneNorm_StillChecksAndSavesTheNextNorm()
    {
        const string bad = "BOE-A-2015-1";
        const string good = "BOE-A-2015-2";
        await SeedQuestionAsync(BoeUrl(bad, "a1"));
        await SeedQuestionAsync(BoeUrl(good, "a1"));
        _boe.SetNorm(bad, BoeUpdate, (new string('x', 51), OldDate));
        Norm(good, BoeUpdate, OldDate, OldDate);
        var logger = new CollectingLogger();

        var result = await RunAsync(logger: logger);

        result.NormsChecked.ShouldBe(1);
        (await CheckedAtAsync(bad)).ShouldBeNull();
        (await CheckedAtAsync(good)).ShouldBe(Start);
        logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains(bad, StringComparison.Ordinal));
        await using var db = CreateContext();
        (await db.LegalNorms.AnyAsync(n => n.Id == bad, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_CitedBlocksMissingFromIndex_LogsOneWarningWithThem()
    {
        const string norm = "BOE-A-2015-10565";
        await SeedQuestionAsync(BoeUrl(norm, "a1"));
        await SeedQuestionAsync(BoeUrl(norm, "a99"));
        await SeedQuestionAsync(BoeUrl(norm, "a99"));
        await SeedQuestionAsync(BoeUrl(norm));
        Norm(norm, BoeUpdate, OldDate, OldDate);
        var logger = new CollectingLogger();

        await RunAsync(logger: logger);

        var warning = logger.Entries.Where(e => e.Level == LogLevel.Warning).ShouldHaveSingleItem();
        warning.Message.ShouldBe($"Legal norm {norm}: cited blocks not found in the BOE index: a99");
    }

    [Fact]
    public async Task RunAsync_InvalidJsonBody_SkipsNormAndStoresNothing()
    {
        const string norm = "BOE-A-2015-10565";
        await SeedQuestionAsync(BoeUrl(norm, "a1"));
        _boe.SetStatus(norm, HttpStatusCode.OK);

        var result = await RunAsync();

        // An empty 200 body is not valid JSON: the norm is skipped and nothing is stored.
        result.NormsChecked.ShouldBe(0);
        (await CheckedAtAsync(norm)).ShouldBeNull();
    }
}