using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

/// <summary>The time spent and the countdown of the practical case screen (spec 0072). The test case lasts 45 minutes.</summary>
public sealed class PracticalCaseClockViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly FakeDraftStore _drafts = new();

    private readonly FakeClockStore _clocks = new();

    private readonly FakeAppLifecycle _lifecycle = new();

    private readonly OfflineDoubles _offline = new();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    public PracticalCaseClockViewModelTests()
    {
        _api.GetPracticalCaseAsync(PracticalCaseTestData.CaseId, Arg.Any<CancellationToken>()).Returns(PracticalCaseTestData.Case());
        _api.GetGradingQuotaAsync(Arg.Any<CancellationToken>()).Returns(PracticalCaseTestData.Quota());
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
    }

    private async Task<PracticalCaseViewModel> LoadedAsync()
    {
        var sut = new PracticalCaseViewModel(
            _api, Substitute.For<INavigationService>(), _dialogs, _drafts, _clocks, _lifecycle, _offline.State, _time, _announcer, NullLogger<PracticalCaseViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.PracticalCaseId] = PracticalCaseTestData.CaseId });
        await sut.OnAppearingAsync();
        return sut;
    }

    private static PracticalCaseClock Saved(int seconds, bool enabled) => new(seconds, enabled, DateTimeOffset.UtcNow);

    [Fact]
    public async Task OnAppearingAsync_WithSavedClock_RestoresTheTimeAndTheSwitch()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved(600, true);

        var sut = await LoadedAsync();

        sut.Clock.IsAvailable.ShouldBeTrue();
        sut.Clock.IsCountdownEnabled.ShouldBeTrue();
        sut.Clock.ElapsedSeconds.ShouldBe(600);
        sut.Clock.ClockText.ShouldBe("35:00");
        sut.Clock.CountdownLabel.ShouldBe("Cuenta atrás de 45 min");
    }

    [Fact]
    public async Task OnAppearingAsync_WithoutSavedClock_StartsAtZeroWithTheLastChoice()
    {
        _clocks.CountdownDefault = true;

        var sut = await LoadedAsync();

        sut.Clock.IsCountdownEnabled.ShouldBeTrue();
        sut.Clock.ElapsedSeconds.ShouldBe(0);
        sut.Clock.ClockText.ShouldBe("45:00");
    }

    [Fact]
    public async Task IsCountdownEnabled_WhenToggled_RemembersTheChoice()
    {
        var sut = await LoadedAsync();
        sut.Clock.IsCountdownEnabled.ShouldBeFalse();

        sut.Clock.IsCountdownEnabled = true;

        _clocks.CountdownDefault.ShouldBeTrue();
        sut.Clock.ShowClock.ShouldBeTrue();
    }

    [Fact]
    public async Task Clock_WithoutCountdown_StillMeasuresTheTime()
    {
        var sut = await LoadedAsync();

        _time.Advance(TimeSpan.FromSeconds(90));

        sut.Clock.ElapsedSeconds.ShouldBe(90);
        sut.Clock.ShowClock.ShouldBeFalse();
    }

    [Fact]
    public async Task Clock_WithCountdown_UpdatesEverySecond()
    {
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();

        _time.Advance(TimeSpan.FromSeconds(3));

        sut.Clock.ClockText.ShouldBe("44:57");
    }

    [Fact]
    public async Task OnDisappearing_PausesAndSavesTheClock()
    {
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(60));

        sut.OnDisappearing();
        _time.Advance(TimeSpan.FromMinutes(10));

        sut.Clock.ElapsedSeconds.ShouldBe(60);
        _clocks.Clocks[PracticalCaseTestData.CaseId].ElapsedSeconds.ShouldBe(60);
        _clocks.Clocks[PracticalCaseTestData.CaseId].CountdownEnabled.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_AfterLeaving_ContinuesFromWhereItStopped()
    {
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(60));
        sut.OnDisappearing();
        _time.Advance(TimeSpan.FromMinutes(10));

        await sut.OnAppearingAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.Clock.ElapsedSeconds.ShouldBe(90);
    }

    [Fact]
    public async Task OnAppearingAsync_LoadFinishesInTheBackground_DoesNotCountUntilResumed()
    {
        var pending = new TaskCompletionSource<Contracts.PracticalCases.PracticalCaseResponse>();
        _api.GetPracticalCaseAsync(PracticalCaseTestData.CaseId, Arg.Any<CancellationToken>()).Returns(pending.Task);
        var sut = new PracticalCaseViewModel(
            _api, Substitute.For<INavigationService>(), _dialogs, _drafts, _clocks, _lifecycle, _offline.State, _time, _announcer, NullLogger<PracticalCaseViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.PracticalCaseId] = PracticalCaseTestData.CaseId });
        var appearing = sut.OnAppearingAsync();

        _lifecycle.Stop();
        pending.SetResult(PracticalCaseTestData.Case());
        await appearing;
        _time.Advance(TimeSpan.FromMinutes(5));

        sut.Clock.ElapsedSeconds.ShouldBe(0);

        _lifecycle.Resume();
        _time.Advance(TimeSpan.FromSeconds(20));
        sut.Clock.ElapsedSeconds.ShouldBe(20);
    }

    [Fact]
    public async Task AppStopped_PausesAndSavesAndResumedContinues()
    {
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(60));

        _lifecycle.Stop();
        _time.Advance(TimeSpan.FromMinutes(10));

        sut.Clock.ElapsedSeconds.ShouldBe(60);
        _clocks.Clocks[PracticalCaseTestData.CaseId].ElapsedSeconds.ShouldBe(60);

        _lifecycle.Resume();
        _time.Advance(TimeSpan.FromSeconds(20));
        sut.Clock.ElapsedSeconds.ShouldBe(80);
    }

    [Fact]
    public async Task OnDisappearing_NothingWrittenAndNoCountdown_DeletesTheClock()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved(300, false);
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.OnDisappearing();

        _clocks.Clocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task OnDisappearing_SomethingWrittenAndNoCountdown_SavesTheClock()
    {
        var sut = await LoadedAsync();
        sut.Parts[0].Answer = "algo";
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.OnDisappearing();

        var clock = _clocks.Clocks[PracticalCaseTestData.CaseId];
        clock.ElapsedSeconds.ShouldBe(30);
        clock.CountdownEnabled.ShouldBeFalse();
    }

    [Fact]
    public async Task OnDisappearing_UnsubscribesFromTheLifecycle()
    {
        var sut = await LoadedAsync();
        _lifecycle.HasListeners.ShouldBeTrue();

        sut.OnDisappearing();

        _lifecycle.HasListeners.ShouldBeFalse();
    }

    [Fact]
    public async Task SubmitCommand_SendsTheSecondsSpent()
    {
        _api.SubmitGradingAsync(PracticalCaseTestData.CaseId, Arg.Any<SubmitGradingRequest>(), Arg.Any<CancellationToken>())
            .Returns(PracticalCaseTestData.Grading("Pending"));
        var sut = await LoadedAsync();
        sut.Parts[0].Answer = "algo";
        _time.Advance(TimeSpan.FromSeconds(125.9));

        await sut.SubmitCommand.ExecuteAsync(null);

        await _api.Received(1).SubmitGradingAsync(
            PracticalCaseTestData.CaseId,
            Arg.Is<SubmitGradingRequest>(r => r.TimeSpentSeconds == 125),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SubmitCommand_Accepted_DeletesTheClock()
    {
        _api.SubmitGradingAsync(PracticalCaseTestData.CaseId, Arg.Any<SubmitGradingRequest>(), Arg.Any<CancellationToken>())
            .Returns(PracticalCaseTestData.Grading("Pending"));
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        sut.Parts[0].Answer = "algo";
        _time.Advance(TimeSpan.FromSeconds(30));

        await sut.SubmitCommand.ExecuteAsync(null);
        sut.OnDisappearing();

        _clocks.Clocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task SubmitCommand_Conflict_KeepsTheClockRunning()
    {
        var conflict = await PracticalCaseTestData.ApiExceptionAsync(HttpStatusCode.Conflict, "grading.already_pending");
        _api.SubmitGradingAsync(PracticalCaseTestData.CaseId, Arg.Any<SubmitGradingRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(conflict);
        _api.GetGradingsAsync(0, 1, Arg.Any<CancellationToken>()).Returns(Array.Empty<GradingSummaryResponse>());
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        sut.Parts[0].Answer = "algo";
        _time.Advance(TimeSpan.FromSeconds(30));

        await sut.SubmitCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.Clock.ElapsedSeconds.ShouldBe(60);
        _clocks.Clocks.ShouldContainKey(PracticalCaseTestData.CaseId);
    }

    [Fact]
    public async Task Clock_CrossingFiveMinutes_AnnouncesItOnce()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved((40 * 60) - 3, true);
        var sut = await LoadedAsync();

        _time.Advance(TimeSpan.FromSeconds(10));
        _time.Advance(TimeSpan.FromSeconds(10));

        _announcer.Received(1).Announce(PracticalCaseTexts.FiveMinutesLeft);
        sut.Clock.IsTimeLow.ShouldBeTrue();
        sut.Clock.HasTimeUpNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task Clock_TimeUp_AnnouncesItShowsTheNoticeAndCountsOvertime()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved((45 * 60) - 2, true);
        var sut = await LoadedAsync();

        _time.Advance(TimeSpan.FromSeconds(5));

        _announcer.Received(1).Announce(PracticalCaseTexts.TimeUp);
        sut.Clock.TimeUpNotice.ShouldBe(PracticalCaseTexts.TimeUpNotice);
        sut.Clock.ClockText.ShouldBe("+00:03");
        sut.Clock.IsTimeLow.ShouldBeTrue();
        sut.SubmitCommand.CanExecute(null).ShouldBe(false); // nothing written yet, but never blocked by time
        sut.Parts[0].Answer = "algo";
        sut.SubmitCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Clock_AlreadyOvertimeWhenLoaded_ShowsTheNoticeWithoutAnnouncing()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved(50 * 60, true);

        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Clock.HasTimeUpNotice.ShouldBeTrue();
        _announcer.DidNotReceiveWithAnyArgs().Announce(default!);
    }

    [Fact]
    public async Task Clock_CountdownTurnedOnAfterTheFiveMinuteMark_DoesNotAnnounceItLate()
    {
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromMinutes(41));

        sut.Clock.IsCountdownEnabled = true;
        _time.Advance(TimeSpan.FromSeconds(5));

        _announcer.DidNotReceiveWithAnyArgs().Announce(default!);
    }

    [Fact]
    public async Task ResetTimeCommand_Confirmed_ZerosTheTimeAndSavesIt()
    {
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved(46 * 60, true);
        var sut = await LoadedAsync();

        await sut.Clock.ResetTimeCommand.ExecuteAsync(null);

        sut.Clock.ElapsedSeconds.ShouldBe(0);
        sut.Clock.ClockText.ShouldBe("45:00");
        sut.Clock.HasTimeUpNotice.ShouldBeFalse();
        _clocks.Clocks[PracticalCaseTestData.CaseId].ElapsedSeconds.ShouldBe(0);
    }

    [Fact]
    public async Task ResetTimeCommand_Cancelled_KeepsTheTime()
    {
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);
        _clocks.Clocks[PracticalCaseTestData.CaseId] = Saved(600, true);
        var sut = await LoadedAsync();

        await sut.Clock.ResetTimeCommand.ExecuteAsync(null);

        sut.Clock.ElapsedSeconds.ShouldBe(600);
    }
}