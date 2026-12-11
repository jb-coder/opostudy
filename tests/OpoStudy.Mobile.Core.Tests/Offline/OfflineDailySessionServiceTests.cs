using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class OfflineDailySessionServiceTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;

    private readonly TempDatabase _temp = new();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
    private readonly LocalQuizStore _store;
    private readonly DailySessionStore _sessions;
    private readonly OfflineContentStore _content;

    public OfflineDailySessionServiceTests()
    {
        _auth.UserId.Returns("user-a");
        _store = new LocalQuizStore(_temp.Database);
        _sessions = new DailySessionStore(_temp.Database);
        var api = Substitute.For<IOpoStudyApi>();
        api.GetOfflineContentAsync(ExamId, Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(OfflineTestData.ContentResponse(HttpStatusCode.OK, OfflineTestData.Content(topics: 3, questionsPerTopic: 3)));
        _content = new OfflineContentStore(api, _temp.Database, _time, NullLogger<OfflineContentStore>.Instance);
        _content.RefreshAsync(ExamId, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private OfflineQuizService CreateSut() => new(
        _store,
        new KnownMistakeStore(_temp.Database),
        _sessions,
        Substitute.For<ISavedQuizSetupStore>(),
        _content,
        _auth,
        _time,
        NullLogger<OfflineQuizService>.Instance,
        new Random(1));

    private static DailySessionItemResponse Item(int topic, int question, string source) =>
        new(OfflineTestData.QuestionId(topic, question), OfflineTestData.TopicId(topic), source);

    private static DailySessionResponse Preview(int size, params DailySessionItemResponse[] items) =>
        new(ExamId, new DateOnly(2026, 3, 1), size, items.Length, 0, 0, 0, 0, 10, 4, false, items);

    [Fact]
    public async Task GetDailySessionAsync_WithoutCopy_ReturnsNull() =>
        (await CreateSut().GetDailySessionAsync(ExamId, Ct)).ShouldBeNull();

    [Fact]
    public async Task GetDailySessionAsync_WithoutContent_ReturnsNull()
    {
        var sut = CreateSut();
        var otherExam = Guid.NewGuid();
        await sut.SaveDailySessionAsync(otherExam, Preview(1, Item(1, 1, "Due")), Ct);

        (await sut.GetDailySessionAsync(otherExam, Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task GetDailySessionAsync_CopyAsBigAsSize_ReturnsItsItemsInOrderWithCounts()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(4, Item(2, 1, "Due"), Item(1, 3, "Mistake"), Item(3, 2, "Unseen"), Item(1, 1, "Unseen")), Ct);

        var session = await sut.GetDailySessionAsync(ExamId, Ct);

        session.ShouldNotBeNull();
        session.Items.Select(i => i.QuestionId).ShouldBe(
            [OfflineTestData.QuestionId(2, 1), OfflineTestData.QuestionId(1, 3), OfflineTestData.QuestionId(3, 2), OfflineTestData.QuestionId(1, 1)]);
        (session.Size, session.QuestionCount).ShouldBe((4, 4));
        (session.DueCount, session.MistakeCount, session.UnseenCount, session.PracticeCount).ShouldBe((1, 1, 2, 0));
        session.Today.ShouldBe(new DateOnly(2026, 3, 1));
        session.ExamId.ShouldBe(ExamId);
    }

    [Fact]
    public async Task GetDailySessionAsync_ItemsMissingFromTheCache_AreReplacedByPractice()
    {
        var sut = CreateSut();
        var unknown = new DailySessionItemResponse(Guid.NewGuid(), OfflineTestData.TopicId(1), "Due");
        await sut.SaveDailySessionAsync(ExamId, Preview(2, unknown, Item(1, 1, "Mistake")), Ct);

        var session = await sut.GetDailySessionAsync(ExamId, Ct);

        session.ShouldNotBeNull();
        session.QuestionCount.ShouldBe(2);
        session.Items.ShouldNotContain(i => i.QuestionId == unknown.QuestionId);
        (session.DueCount, session.MistakeCount, session.PracticeCount).ShouldBe((0, 1, 1));
    }

    [Fact]
    public async Task GetDailySessionAsync_FewerItemsThanSize_FillsWithPracticeFromTheCacheByTurnsWithoutRepeating()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(6, Item(2, 1, "Due"), Item(1, 1, "Unseen"), Item(3, 1, "Unseen")), Ct);

        var session = await sut.GetDailySessionAsync(ExamId, Ct);

        session.ShouldNotBeNull();
        session.QuestionCount.ShouldBe(6);
        session.PracticeCount.ShouldBe(3);
        session.Items.Select(i => i.QuestionId).Distinct().Count().ShouldBe(6);
        var practice = session.Items.Where(i => i.Source == "Practice").ToList();
        practice.Select(i => i.TopicId).ShouldBe([OfflineTestData.TopicId(2), OfflineTestData.TopicId(1), OfflineTestData.TopicId(3)]);
        practice.ShouldAllBe(i => i.QuestionId != OfflineTestData.QuestionId(2, 1) && i.QuestionId != OfflineTestData.QuestionId(1, 1) && i.QuestionId != OfflineTestData.QuestionId(3, 1));
    }

    [Fact]
    public async Task GetDailySessionAsync_SizeBeyondTheCache_StopsWhenTheCacheRunsOut()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(100, Item(1, 1, "Due")), Ct);

        var session = await sut.GetDailySessionAsync(ExamId, Ct);

        session.ShouldNotBeNull();
        session.QuestionCount.ShouldBe(9);
    }

    [Fact]
    public async Task RecordAnswerAsync_RemovesTheQuestionFromTheCopy()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(2, Item(1, 1, "Due"), Item(2, 2, "Mistake")), Ct);

        await sut.RecordAnswerAsync(ExamId, OfflineTestData.QuestionId(1, 1), true, Ct);

        var copy = await _sessions.GetAsync("user-a", ExamId, Ct);
        copy.ShouldNotBeNull();
        copy.Items.ShouldBe([Item(2, 2, "Mistake")]);
        var session = await sut.GetDailySessionAsync(ExamId, Ct);
        session.ShouldNotBeNull();
        session.DueCount.ShouldBe(0);
        session.MistakeCount.ShouldBe(1);
        session.QuestionCount.ShouldBe(2);
        session.PracticeCount.ShouldBe(1);
    }

    [Fact]
    public async Task SaveDailySessionAsync_Twice_ReplacesTheCopy()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(1, Item(1, 1, "Due")), Ct);

        await sut.SaveDailySessionAsync(ExamId, Preview(1, Item(3, 3, "Unseen")), Ct);

        var session = await sut.GetDailySessionAsync(ExamId, Ct);
        session.ShouldNotBeNull();
        session.Items.ShouldBe([Item(3, 3, "Unseen")]);
    }

    [Fact]
    public async Task CreateDailySessionAsync_CreatesTheLocalQuizInTheOrderOfTheSession()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(3, Item(3, 1, "Due"), Item(1, 2, "Mistake"), Item(2, 3, "Unseen")), Ct);

        var quiz = await sut.CreateDailySessionAsync(ExamId, Ct);

        quiz.Mode.ShouldBe("DailySession");
        quiz.TopicId.ShouldBeNull();
        quiz.ExamId.ShouldBe(ExamId);
        quiz.Questions.OrderBy(q => q.Order).Select(q => q.QuestionId).ShouldBe(
            [OfflineTestData.QuestionId(3, 1), OfflineTestData.QuestionId(1, 2), OfflineTestData.QuestionId(2, 3)]);
        var stored = await sut.GetAsync(quiz.Id, Ct);
        stored.ShouldNotBeNull();
        var local = await sut.GetLatestUnfinishedAsync(Ct);
        local.ShouldNotBeNull();
        local.Mode.ShouldBe("DailySession");
        local.Title.ShouldBe("Estudiar hoy");
    }

    [Fact]
    public async Task CreateDailySessionAsync_AnsweringAQuestion_RemovesItFromTheCopy()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(2, Item(1, 1, "Due"), Item(1, 2, "Due")), Ct);
        var quiz = await sut.CreateDailySessionAsync(ExamId, Ct);

        await sut.AnswerAsync(quiz.Id, OfflineTestData.QuestionId(1, 1), OfflineTestData.CorrectOptionId(1, 1), null, null, Ct);

        (await _sessions.GetAsync("user-a", ExamId, Ct))!.Items.ShouldBe([Item(1, 2, "Due")]);
    }

    [Fact]
    public async Task CreateDailySessionAsync_WithoutCopy_ThrowsNeedsConnection()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => CreateSut().CreateDailySessionAsync(ExamId, Ct));

        ex.Message.ShouldBe("Para estudiar hoy sin conexión, abre antes Inicio con conexión.");
    }

    [Fact]
    public async Task CreateDailySessionAsync_WithoutContent_ThrowsNoContentDownloaded()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => CreateSut().CreateDailySessionAsync(Guid.NewGuid(), Ct));

        ex.Message.ShouldBe(OfflineQuizException.NoContentDownloaded);
    }

    [Fact]
    public async Task CreateDailySessionAsync_EmptySession_ThrowsNoQuestionsAvailable()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(0), Ct);

        var ex = await Should.ThrowAsync<OfflineQuizException>(() => sut.CreateDailySessionAsync(ExamId, Ct));

        ex.Message.ShouldBe(OfflineQuizException.NoQuestionsAvailable);
    }

    [Fact]
    public async Task DeleteUserDataAsync_DeletesTheCopyOfThatUser()
    {
        var sut = CreateSut();
        await sut.SaveDailySessionAsync(ExamId, Preview(1, Item(1, 1, "Due")), Ct);

        await sut.DeleteUserDataAsync("user-a", Ct);

        (await _sessions.GetAsync("user-a", ExamId, Ct)).ShouldBeNull();
    }
}
