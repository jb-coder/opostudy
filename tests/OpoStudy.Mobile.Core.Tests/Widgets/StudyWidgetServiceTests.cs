using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Contracts.Reviews;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Widgets;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Widgets;

public sealed class StudyWidgetServiceTests
{
    private readonly FakeReminderStore _store = new();

    private readonly FakePreferencesStore _preferences = new();

    private readonly IStudyWidgetUpdater _updater = Substitute.For<IStudyWidgetUpdater>();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 20, 10, 0, 0, TimeSpan.Zero));

    private static readonly Guid ExamId = Guid.NewGuid();

    private static DueReviewSummaryResponse Summary(params ExamDueReviewsResponse[] exams) => new(exams.Sum(e => e.Count), exams);

    public StudyWidgetServiceTests() => _time.SetLocalTimeZone(TimeZoneInfo.Utc);

    private StudyWidgetService CreateSut() => new(_store, _preferences, _updater, _time);

    [Fact]
    public void SaveDueReviews_Count_StoresTodaySnapshotAndRequestsUpdate()
    {
        var sut = CreateSut();
        _store.Snapshot = new ReminderSnapshot(new DateOnly(2026, 11, 20), 3, 10, false, 2);

        sut.SaveDueReviews(ExamId, 7);

        _preferences.Values.ShouldContainKey("widget.due-reviews");
        sut.GetContent().Reviews.ShouldBe("7");
        _updater.Received(1).RequestUpdate();
    }

    [Fact]
    public void Refresh_Called_OnlyRequestsUpdate()
    {
        CreateSut().Refresh();

        _updater.Received(1).RequestUpdate();
        _preferences.Values.ShouldBeEmpty();
    }

    [Fact]
    public void OnSignedOut_DueReviewsStored_RemovesThemAndRequestsUpdate()
    {
        var sut = CreateSut();
        sut.SaveDueReviews(ExamId, 7);
        _updater.ClearReceivedCalls();

        sut.OnSignedOut();

        _preferences.Values.ShouldNotContainKey("widget.due-reviews");
        _updater.Received(1).RequestUpdate();
    }

    [Fact]
    public void GetContent_CorruptDueReviews_ShowsDash()
    {
        _store.Snapshot = new ReminderSnapshot(new DateOnly(2026, 11, 20), 3, 10, false, 2);
        _preferences.Values["widget.due-reviews"] = "{not json";

        CreateSut().GetContent().Reviews.ShouldBe("—");
    }

    [Fact]
    public void GetContent_NoSnapshot_IsSignedOut()
    {
        CreateSut().GetContent().SignedIn.ShouldBeFalse();
    }

    private void SignedIn() => _store.Snapshot = new ReminderSnapshot(new DateOnly(2026, 11, 20), 3, 10, false, 2);

    [Fact]
    public void UpdateDueReviews_NoProgress_DoesNotSave()
    {
        var sut = CreateSut();
        sut.SaveDueReviews(ExamId, 1);
        _updater.ClearReceivedCalls();

        sut.UpdateDueReviews(Summary(new ExamDueReviewsResponse(ExamId, "A", 9)));

        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":1");
        _updater.DidNotReceive().RequestUpdate();
    }

    [Fact]
    public void UpdateDueReviews_NoDueReviewsSnapshot_DoesNotSave()
    {
        SignedIn();

        CreateSut().UpdateDueReviews(Summary(new ExamDueReviewsResponse(ExamId, "A", 9)));

        _preferences.Values.ShouldNotContainKey("widget.due-reviews");
    }

    [Fact]
    public void UpdateDueReviews_SnapshotWithoutExam_DoesNotSave()
    {
        SignedIn();
        const string old = "{\"Date\":\"2026-11-20\",\"Count\":3}";
        _preferences.Values["widget.due-reviews"] = old;

        CreateSut().UpdateDueReviews(Summary(new ExamDueReviewsResponse(ExamId, "A", 9)));

        _preferences.Values["widget.due-reviews"].ShouldBe(old);
    }

    [Fact]
    public void UpdateDueReviews_ExamMissingFromSummary_SavesZero()
    {
        SignedIn();
        var sut = CreateSut();
        sut.SaveDueReviews(ExamId, 5);

        sut.UpdateDueReviews(Summary(new ExamDueReviewsResponse(Guid.NewGuid(), "B", 4)));

        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":0");
    }

    [Fact]
    public void UpdateDueReviews_ExamPresent_SavesItsCountAndRequestsUpdate()
    {
        SignedIn();
        var sut = CreateSut();
        sut.SaveDueReviews(ExamId, 5);
        _updater.ClearReceivedCalls();

        sut.UpdateDueReviews(Summary(new ExamDueReviewsResponse(Guid.NewGuid(), "B", 4), new ExamDueReviewsResponse(ExamId, "A", 9)));

        sut.GetContent().Reviews.ShouldBe("9");
        _updater.Received(1).RequestUpdate();
    }
}
