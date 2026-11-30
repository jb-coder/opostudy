using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class KnownMistakeStoreTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;
    private static readonly Guid OtherExamId = Guid.Parse("11111111-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TempDatabase _temp = new();
    private readonly KnownMistakeStore _sut;
    private readonly LocalQuizStore _quizzes;

    public KnownMistakeStoreTests()
    {
        _sut = new KnownMistakeStore(_temp.Database);
        _quizzes = new LocalQuizStore(_temp.Database);
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid Q(int topic, int question) => OfflineTestData.QuestionId(topic, question);

    private static Guid T(int topic) => OfflineTestData.TopicId(topic);

    private static MistakeSummaryResponse Summary(params (int Topic, int[] Questions)[] topics)
    {
        IReadOnlyList<TopicMistakeCountResponse> list =
        [
            .. topics.Select(t => new TopicMistakeCountResponse(T(t.Topic), t.Questions.Length, [.. t.Questions.Select(q => Q(t.Topic, q))])),
        ];
        return new MistakeSummaryResponse(list.Sum(t => t.Count), list);
    }

    private async Task<Guid> InsertQuizAsync(string userId, Guid? topicId, DateTimeOffset startedAt, params LocalAnswer[] answers)
    {
        var id = Guid.CreateVersion7();
        await _quizzes.InsertAsync(
            new LocalQuiz(id, userId, ExamId, topicId, "Random", "Test", startedAt, [.. answers.Select(a => a.QuestionId)], false),
            answers,
            Ct);
        return id;
    }

    private static LocalAnswer Answer(Guid question, DateTimeOffset at, bool correct, bool synced = false) =>
        new(question, Guid.NewGuid(), at, correct, synced);

    [Fact]
    public async Task GetAsync_WithoutSnapshot_ReturnsNull() =>
        (await _sut.GetAsync("user-a", ExamId, Ct)).ShouldBeNull();

    [Fact]
    public async Task GetAsync_SnapshotWithoutMistakes_ReturnsEmptyDictionary()
    {
        await _sut.ReplaceAsync("user-a", ExamId, new MistakeSummaryResponse(0, []), Now, null, Ct);

        var known = await _sut.GetAsync("user-a", ExamId, Ct);

        known.ShouldNotBeNull();
        known.FetchedAt.ShouldBe(Now);
        known.TopicByQuestion.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReplaceAsync_ExistingCopy_ReplacesIt()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1, 2]), (2, [1])), Now, null, Ct);

        await _sut.ReplaceAsync("user-a", ExamId, Summary((2, [3])), Now.AddHours(1), null, Ct);

        var known = await _sut.GetAsync("user-a", ExamId, Ct);
        known.ShouldNotBeNull();
        known.FetchedAt.ShouldBe(Now.AddHours(1));
        known.TopicByQuestion.ShouldBe(new Dictionary<Guid, Guid> { [Q(2, 3)] = T(2) });
    }

    [Fact]
    public async Task ReplaceAsync_OtherExamOrUser_IsNotTouched()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1])), Now, null, Ct);
        await _sut.ReplaceAsync("user-b", ExamId, Summary((1, [2])), Now, null, Ct);
        await _sut.ReplaceAsync("user-a", OtherExamId, Summary((2, [1])), Now, null, Ct);

        await _sut.ReplaceAsync("user-a", ExamId, Summary(), Now, null, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.ShouldBeEmpty();
        (await _sut.GetAsync("user-b", ExamId, Ct))!.TopicByQuestion.Keys.ShouldBe([Q(1, 2)]);
        (await _sut.GetAsync("user-a", OtherExamId, Ct))!.TopicByQuestion.Keys.ShouldBe([Q(2, 1)]);
    }

    [Fact]
    public async Task ApplyAnswerAsync_IncorrectAnswer_AddsTheMistake()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary(), Now, null, Ct);

        await _sut.ApplyAnswerAsync("user-a", ExamId, Q(1, 1), T(1), isCorrect: false, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.ShouldBe(new Dictionary<Guid, Guid> { [Q(1, 1)] = T(1) });
    }

    [Fact]
    public async Task ApplyAnswerAsync_CorrectAnswer_RemovesTheMistake()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1, 2])), Now, null, Ct);

        await _sut.ApplyAnswerAsync("user-a", ExamId, Q(1, 1), T(1), isCorrect: true, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.Keys.ShouldBe([Q(1, 2)]);
    }

    [Fact]
    public async Task ApplyAnswerAsync_IncorrectAnswerWithoutTopic_DoesNothing()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary(), Now, null, Ct);

        await _sut.ApplyAnswerAsync("user-a", ExamId, Q(1, 1), null, isCorrect: false, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.ShouldBeEmpty();
    }

    [Fact]
    public async Task ApplyAnswerAsync_WithoutSnapshot_DoesNotCreateOne()
    {
        await _sut.ApplyAnswerAsync("user-a", ExamId, Q(1, 1), T(1), isCorrect: false, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task ReplaceAsync_UnsyncedAnswers_AreReappliedInOrder()
    {
        // The server copy has Q1 and Q2 as mistakes. Offline: Q1 answered correctly, Q3 wrongly, and Q2 wrongly then correctly.
        await InsertQuizAsync(
            "user-a",
            null,
            Now,
            Answer(Q(1, 1), Now.AddMinutes(1), correct: true),
            Answer(Q(1, 3), Now.AddMinutes(2), correct: false),
            Answer(Q(1, 2), Now.AddMinutes(3), correct: false));
        await InsertQuizAsync("user-a", null, Now.AddMinutes(10), Answer(Q(1, 2), Now.AddMinutes(11), correct: true));
        var topics = new Dictionary<Guid, Guid> { [Q(1, 1)] = T(1), [Q(1, 2)] = T(1), [Q(1, 3)] = T(1) };

        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1, 2])), Now.AddHours(1), topics, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.ShouldBe(new Dictionary<Guid, Guid> { [Q(1, 3)] = T(1) });
    }

    [Fact]
    public async Task ReplaceAsync_UnsyncedIncorrectAnswerWithoutTopicMap_UsesTheQuizTopic()
    {
        await InsertQuizAsync("user-a", T(1), Now, Answer(Q(1, 3), Now.AddMinutes(1), correct: false));

        await _sut.ReplaceAsync("user-a", ExamId, Summary(), Now.AddHours(1), null, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.ShouldBe(new Dictionary<Guid, Guid> { [Q(1, 3)] = T(1) });
    }

    [Fact]
    public async Task ReplaceAsync_SyncedAnswersAndOtherUsersAnswers_AreNotReapplied()
    {
        await InsertQuizAsync("user-a", null, Now, Answer(Q(1, 1), Now.AddMinutes(1), correct: true, synced: true));
        await InsertQuizAsync("user-b", null, Now, Answer(Q(1, 1), Now.AddMinutes(1), correct: true));

        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1])), Now.AddHours(1), null, Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct))!.TopicByQuestion.Keys.ShouldBe([Q(1, 1)]);
    }

    [Fact]
    public async Task DeleteUserDataAsync_RemovesOnlyThatUser()
    {
        await _sut.ReplaceAsync("user-a", ExamId, Summary((1, [1])), Now, null, Ct);
        await _sut.ReplaceAsync("user-a", OtherExamId, Summary((1, [1])), Now, null, Ct);
        await _sut.ReplaceAsync("user-b", ExamId, Summary((1, [2])), Now, null, Ct);

        await _sut.DeleteUserDataAsync("user-a", Ct);

        (await _sut.GetAsync("user-a", ExamId, Ct)).ShouldBeNull();
        (await _sut.GetAsync("user-a", OtherExamId, Ct)).ShouldBeNull();
        (await _sut.GetAsync("user-b", ExamId, Ct))!.TopicByQuestion.Keys.ShouldBe([Q(1, 2)]);
    }
}