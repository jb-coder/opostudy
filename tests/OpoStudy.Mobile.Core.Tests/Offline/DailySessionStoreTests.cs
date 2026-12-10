using OpoStudy.Contracts.DailySessions;
using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class DailySessionStoreTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;
    private static readonly Guid OtherExamId = Guid.Parse("11111111-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TempDatabase _temp = new();
    private readonly DailySessionStore _sut;

    public DailySessionStoreTests() => _sut = new DailySessionStore(_temp.Database);

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DailySessionItemResponse Item(int topic, int question, string source) =>
        new(OfflineTestData.QuestionId(topic, question), OfflineTestData.TopicId(topic), source);

    [Fact]
    public async Task GetAsync_WithoutCopy_ReturnsNull() =>
        (await _sut.GetAsync("u1", ExamId, Ct)).ShouldBeNull();

    [Fact]
    public async Task ReplaceAsync_ThenGet_KeepsSizeDateAndItemsInOrder()
    {
        DailySessionItemResponse[] items = [Item(2, 1, "Due"), Item(1, 3, "Mistake"), Item(1, 1, "Unseen")];

        await _sut.ReplaceAsync("u1", ExamId, 5, items, Now, Ct);
        var copy = await _sut.GetAsync("u1", ExamId, Ct);

        copy.ShouldNotBeNull();
        copy.Size.ShouldBe(5);
        copy.FetchedAt.ShouldBe(Now);
        copy.Items.ShouldBe(items);
    }

    [Fact]
    public async Task ReplaceAsync_AgainWithOtherItems_ReplacesTheCopy()
    {
        await _sut.ReplaceAsync("u1", ExamId, 5, [Item(1, 1, "Due"), Item(1, 2, "Due")], Now, Ct);

        await _sut.ReplaceAsync("u1", ExamId, 3, [Item(2, 2, "Unseen")], Now.AddHours(1), Ct);
        var copy = await _sut.GetAsync("u1", ExamId, Ct);

        copy.ShouldNotBeNull();
        copy.Size.ShouldBe(3);
        copy.Items.ShouldBe([Item(2, 2, "Unseen")]);
    }

    [Fact]
    public async Task ReplaceAsync_EmptySession_StillCreatesTheCopy()
    {
        await _sut.ReplaceAsync("u1", ExamId, 0, [], Now, Ct);

        var copy = await _sut.GetAsync("u1", ExamId, Ct);

        copy.ShouldNotBeNull();
        copy.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReplaceAsync_OtherUserAndExam_AreIndependent()
    {
        await _sut.ReplaceAsync("u1", ExamId, 2, [Item(1, 1, "Due")], Now, Ct);
        await _sut.ReplaceAsync("u2", ExamId, 2, [Item(1, 2, "Due")], Now, Ct);
        await _sut.ReplaceAsync("u1", OtherExamId, 2, [Item(1, 3, "Due")], Now, Ct);

        (await _sut.GetAsync("u1", ExamId, Ct))!.Items.ShouldBe([Item(1, 1, "Due")]);
        (await _sut.GetAsync("u2", ExamId, Ct))!.Items.ShouldBe([Item(1, 2, "Due")]);
        (await _sut.GetAsync("u1", OtherExamId, Ct))!.Items.ShouldBe([Item(1, 3, "Due")]);
    }

    [Fact]
    public async Task RemoveQuestionAsync_RemovesOnlyThatQuestionOfThatUserAndExam()
    {
        await _sut.ReplaceAsync("u1", ExamId, 2, [Item(1, 1, "Due"), Item(1, 2, "Due")], Now, Ct);
        await _sut.ReplaceAsync("u2", ExamId, 2, [Item(1, 1, "Due")], Now, Ct);

        await _sut.RemoveQuestionAsync("u1", ExamId, OfflineTestData.QuestionId(1, 1), Ct);

        (await _sut.GetAsync("u1", ExamId, Ct))!.Items.ShouldBe([Item(1, 2, "Due")]);
        (await _sut.GetAsync("u2", ExamId, Ct))!.Items.ShouldBe([Item(1, 1, "Due")]);
    }

    [Fact]
    public async Task RemoveQuestionAsync_WithoutCopy_DoesNothing()
    {
        await _sut.RemoveQuestionAsync("u1", ExamId, Guid.NewGuid(), Ct);

        (await _sut.GetAsync("u1", ExamId, Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task DeleteUserDataAsync_DeletesEveryExamOfThatUserOnly()
    {
        await _sut.ReplaceAsync("u1", ExamId, 2, [Item(1, 1, "Due")], Now, Ct);
        await _sut.ReplaceAsync("u1", OtherExamId, 2, [Item(1, 2, "Due")], Now, Ct);
        await _sut.ReplaceAsync("u2", ExamId, 2, [Item(1, 3, "Due")], Now, Ct);

        await _sut.DeleteUserDataAsync("u1", Ct);

        (await _sut.GetAsync("u1", ExamId, Ct)).ShouldBeNull();
        (await _sut.GetAsync("u1", OtherExamId, Ct)).ShouldBeNull();
        (await _sut.GetAsync("u2", ExamId, Ct)).ShouldNotBeNull();
    }
}
