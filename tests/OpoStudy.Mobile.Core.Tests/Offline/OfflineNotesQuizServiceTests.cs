using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class OfflineNotesQuizServiceTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;

    private readonly TempDatabase _temp = new();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
    private readonly LocalQuizStore _store;
    private readonly OfflineContentStore _content;
    private readonly OfflineQuizService _sut;

    public OfflineNotesQuizServiceTests()
    {
        _auth.UserId.Returns("user-a");
        _store = new LocalQuizStore(_temp.Database);
        var api = Substitute.For<IOpoStudyApi>();
        api.GetOfflineContentAsync(ExamId, Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(OfflineTestData.ContentResponse(HttpStatusCode.OK, OfflineTestData.Content()));
        _content = new OfflineContentStore(api, _temp.Database, _time, NullLogger<OfflineContentStore>.Instance);
        _content.RefreshAsync(ExamId, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
        _sut = new OfflineQuizService(
            _store,
            new KnownMistakeStore(_temp.Database),
            new DailySessionStore(_temp.Database),
            Substitute.For<ISavedQuizSetupStore>(),
            _content,
            _auth,
            _time,
            NullLogger<OfflineQuizService>.Instance,
            new Random(1));
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateNotesAsync_CachedQuestions_CreatesANotesQuizWithThem()
    {
        var ids = new[] { OfflineTestData.QuestionId(1, 1), OfflineTestData.QuestionId(2, 3) };

        var quiz = await _sut.CreateNotesAsync(ExamId, ids, Ct);

        quiz.Mode.ShouldBe("Notes");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Select(q => q.QuestionId).OrderBy(id => id).ShouldBe(ids.OrderBy(id => id));
        (await _store.GetAsync(quiz.Id, "user-a", Ct))!.Title.ShouldBe("Preguntas con nota");
    }

    [Fact]
    public async Task CreateNotesAsync_QuestionsOutsideTheCopyAndDuplicates_AreDropped()
    {
        var known = OfflineTestData.QuestionId(1, 2);

        var quiz = await _sut.CreateNotesAsync(ExamId, [known, known, Guid.NewGuid()], Ct);

        quiz.Questions.ShouldHaveSingleItem().QuestionId.ShouldBe(known);
    }

    [Fact]
    public async Task CreateNotesAsync_NoneCached_ThrowsWithTheNoNotesMessage()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => _sut.CreateNotesAsync(ExamId, [Guid.NewGuid()], Ct));

        ex.Message.ShouldBe("No tienes preguntas con nota aquí.");
    }

    [Fact]
    public async Task CreateNotesAsync_ExamWithoutContent_ThrowsNoContentDownloaded()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => _sut.CreateNotesAsync(Guid.NewGuid(), [Guid.NewGuid()], Ct));

        ex.Message.ShouldBe(OfflineQuizException.NoContentDownloaded);
    }

    [Fact]
    public async Task CreateNotesAsync_WithoutSession_Throws()
    {
        _auth.UserId.Returns((string?)null);

        await Should.ThrowAsync<InvalidOperationException>(() => _sut.CreateNotesAsync(ExamId, [OfflineTestData.QuestionId(1, 1)], Ct));
    }

    [Fact]
    public async Task CreateSearchAsync_CachedQuestions_CreatesASearchQuizWithThemAndNoTopic()
    {
        var ids = new[] { OfflineTestData.QuestionId(1, 1), OfflineTestData.QuestionId(2, 3) };

        var quiz = await _sut.CreateSearchAsync(ExamId, ids, Ct);

        quiz.Mode.ShouldBe("Search");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Select(q => q.QuestionId).OrderBy(id => id).ShouldBe(ids.OrderBy(id => id));
        var stored = (await _store.GetAsync(quiz.Id, "user-a", Ct))!;
        stored.Title.ShouldBe("Resultados de búsqueda");
        stored.Mode.ShouldBe("Search");
    }

    [Fact]
    public async Task CreateSearchAsync_QuestionsOutsideTheCopyAndDuplicates_AreDropped()
    {
        var known = OfflineTestData.QuestionId(1, 2);

        var quiz = await _sut.CreateSearchAsync(ExamId, [known, known, Guid.NewGuid()], Ct);

        quiz.Questions.ShouldHaveSingleItem().QuestionId.ShouldBe(known);
    }

    [Fact]
    public async Task CreateSearchAsync_NoneCached_ThrowsNoQuestionsAvailable()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => _sut.CreateSearchAsync(ExamId, [Guid.NewGuid()], Ct));

        ex.Message.ShouldBe(OfflineQuizException.NoQuestionsAvailable);
    }

    [Fact]
    public async Task CreateSearchAsync_ExamWithoutContent_ThrowsNoContentDownloaded()
    {
        var ex = await Should.ThrowAsync<OfflineQuizException>(() => _sut.CreateSearchAsync(Guid.NewGuid(), [Guid.NewGuid()], Ct));

        ex.Message.ShouldBe(OfflineQuizException.NoContentDownloaded);
    }
}
