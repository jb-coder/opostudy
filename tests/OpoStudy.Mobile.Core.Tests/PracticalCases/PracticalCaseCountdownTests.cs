using Microsoft.Extensions.Time.Testing;

using OpoStudy.Mobile.Core.PracticalCases;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

public sealed class PracticalCaseCountdownTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    private PracticalCaseCountdown Started(int alreadySpentSeconds = 0, int minutes = 60)
    {
        var sut = new PracticalCaseCountdown(_time);
        sut.Start(TimeSpan.FromSeconds(alreadySpentSeconds), minutes);
        sut.Resume();
        return sut;
    }

    [Fact]
    public void Elapsed_WithPreviousTime_AddsWhatIsMeasured()
    {
        var sut = Started(alreadySpentSeconds: 600);

        _time.Advance(TimeSpan.FromSeconds(90));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(690));
        sut.Remaining.ShouldBe(TimeSpan.FromSeconds(3600 - 690));
    }

    [Fact]
    public void Pause_StopsCountingUntilResume()
    {
        var sut = Started();
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.Pause();
        _time.Advance(TimeSpan.FromMinutes(10));
        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(30));

        sut.Resume();
        _time.Advance(TimeSpan.FromSeconds(15));
        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(45));
    }

    [Fact]
    public void Remaining_AfterTheEstimatedTime_IsNegativeAndOvertime()
    {
        var sut = Started(minutes: 10);

        _time.Advance(TimeSpan.FromMinutes(12));

        sut.Remaining.ShouldBe(TimeSpan.FromMinutes(-2));
        sut.IsOvertime.ShouldBeTrue();
    }

    [Fact]
    public void CheckAnnouncement_CrossingFiveMinutes_SaysItOnce()
    {
        var sut = Started(minutes: 60);
        _time.Advance(TimeSpan.FromMinutes(54));
        sut.CheckAnnouncement().ShouldBeNull();

        _time.Advance(TimeSpan.FromMinutes(1));

        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.FiveMinutesLeft);
        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Theory]
    [InlineData(5)]
    [InlineData(3)]
    public void CheckAnnouncement_CaseOfFiveMinutesOrLess_HasNoFiveMinuteWarning(int minutes)
    {
        var sut = Started(minutes: minutes);

        _time.Advance(TimeSpan.FromSeconds(1));

        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Fact]
    public void CheckAnnouncement_FiveMinuteMarkAlreadyCrossedWhenLoaded_DoesNotSayIt()
    {
        var sut = Started(alreadySpentSeconds: 56 * 60, minutes: 60);

        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Fact]
    public void CheckAnnouncement_ReachingZero_SaysTimeUpOnce()
    {
        var sut = Started(minutes: 10);
        _time.Advance(TimeSpan.FromMinutes(5));
        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.FiveMinutesLeft);

        _time.Advance(TimeSpan.FromMinutes(5));

        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.TimeUp);
        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Fact]
    public void CheckAnnouncement_TimeUpAlreadyReachedWhenLoaded_SaysNothing()
    {
        var sut = Started(alreadySpentSeconds: 4000, minutes: 60);

        sut.CheckAnnouncement().ShouldBeNull();
        sut.IsOvertime.ShouldBeTrue();
    }

    [Fact]
    public void CheckAnnouncement_JumpingStraightPastBothMarks_SaysOnlyTimeUp()
    {
        var sut = Started(minutes: 20);

        _time.Advance(TimeSpan.FromMinutes(25));

        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.TimeUp);
        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Fact]
    public void AcknowledgeCrossed_AfterTheMarksPassedWhileHidden_DoesNotSayThemLate()
    {
        var sut = Started(minutes: 60);
        _time.Advance(TimeSpan.FromMinutes(57));

        sut.AcknowledgeCrossed();

        sut.CheckAnnouncement().ShouldBeNull();
    }

    [Fact]
    public void Reset_ClearsTheTimeKeepsRunningAndArmsTheWarningsAgain()
    {
        var sut = Started(minutes: 10);
        _time.Advance(TimeSpan.FromMinutes(11));
        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.TimeUp);

        sut.Reset();

        sut.Elapsed.ShouldBe(TimeSpan.Zero);
        sut.IsRunning.ShouldBeTrue();
        _time.Advance(TimeSpan.FromMinutes(5));
        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.FiveMinutesLeft);
        _time.Advance(TimeSpan.FromMinutes(5));
        sut.CheckAnnouncement().ShouldBe(PracticalCaseTexts.TimeUp);
    }
}
