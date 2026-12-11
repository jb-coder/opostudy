using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// The clock of a practical case (or of its test): it always measures the time spent and, if the user wants,
/// shows it as a countdown with warnings. Shared by <see cref="PracticalCaseViewModel"/> and <see cref="QuizViewModel"/>,
/// which decide when it pauses and resumes (page visible, app in the foreground) and what counts as progress.
/// </summary>
public sealed partial class PracticalCaseClockViewModel(
    IPracticalCaseClockStore store,
    TimeProvider timeProvider,
    IDialogService dialogs,
    string timeUpNotice) : ObservableObject
{
    private static readonly TimeSpan LowTime = TimeSpan.FromMinutes(5);

    private readonly PracticalCaseCountdown _countdown = new(timeProvider);

    private Guid _id;

    private int _estimatedMinutes;

    private bool _started;

    private bool _running;

    private bool _closed;

    private bool _initializing;

    private Func<bool> _hasProgress = () => false;

    private Action<string> _announce = _ => { };

    private SynchronizationContext? _context;

    private ITimer? _timer;

    /// <summary>Whether the case has a duration, so the card (switch and clock) is shown.</summary>
    [ObservableProperty]
    public partial bool IsAvailable { get; set; }

    /// <summary>The countdown switch. The choice is remembered for the next case.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowClock))]
    public partial bool IsCountdownEnabled { get; set; }

    [ObservableProperty]
    public partial string CountdownLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClockText { get; set; } = string.Empty;

    /// <summary>What the screen reader says about the clock; it changes once a minute.</summary>
    [ObservableProperty]
    public partial string ClockDescription { get; set; } = string.Empty;

    /// <summary>Five minutes or less left, or time over.</summary>
    [ObservableProperty]
    public partial bool IsTimeLow { get; set; }

    [ObservableProperty]
    public partial string? TimeUpNotice { get; set; }

    public bool ShowClock => IsAvailable && IsCountdownEnabled;

    public bool HasTimeUpNotice => !string.IsNullOrEmpty(TimeUpNotice);

    /// <summary>Time spent so far, in whole seconds rounded down.</summary>
    public int ElapsedSeconds => (int)Math.Min(_countdown.Elapsed.TotalSeconds, int.MaxValue);

    public TimeSpan Elapsed => _countdown.Elapsed;

    /// <summary>
    /// Loads the clock saved for <paramref name="id"/> (or starts at zero with the last choice of the switch). It does not run
    /// until <see cref="Resume"/>. <paramref name="hasProgress"/> says whether there is anything written or answered;
    /// <paramref name="announce"/> tells the screen reader the warnings.
    /// </summary>
    public void Start(Guid id, int estimatedMinutes, Func<bool> hasProgress, Action<string> announce)
    {
        ArgumentNullException.ThrowIfNull(hasProgress);
        ArgumentNullException.ThrowIfNull(announce);

        StopTimer();
        _context = SynchronizationContext.Current;
        _id = id;
        _estimatedMinutes = estimatedMinutes;
        _hasProgress = hasProgress;
        _announce = announce;
        _closed = false;
        _started = estimatedMinutes > 0;
        IsAvailable = _started;
        if (!_started)
        {
            return;
        }

        var saved = store.Find(id);
        _countdown.Start(TimeSpan.FromSeconds(saved?.ElapsedSeconds ?? 0), estimatedMinutes);
        _initializing = true;
        try
        {
            IsCountdownEnabled = saved?.CountdownEnabled ?? store.GetCountdownDefault();
        }
        finally
        {
            _initializing = false;
        }

        CountdownLabel = PracticalCaseTexts.CountdownLabel(estimatedMinutes);
        OnPropertyChanged(nameof(ShowClock));
        Refresh();
        if (_running)
        {
            Resume();
        }
    }

    /// <summary>Continues measuring (the page is visible and the app in the foreground). Does nothing before <see cref="Start"/>.</summary>
    public void Resume()
    {
        _running = true;
        if (!_started || _closed)
        {
            return;
        }

        _countdown.Resume();
        Refresh();
        if (IsCountdownEnabled)
        {
            StartTimer();
        }
    }

    public void Pause()
    {
        _running = false;
        StopTimer();
        if (_started)
        {
            _countdown.Pause();
            Refresh();
        }
    }

    /// <summary>Stores the time, only if the countdown is on or there is progress; otherwise it clears it. It never throws.</summary>
    public void Save()
    {
        if (!_started || _closed)
        {
            return;
        }

        try
        {
            if (IsCountdownEnabled || _hasProgress())
            {
                store.Save(_id, new PracticalCaseClock(ElapsedSeconds, IsCountdownEnabled, timeProvider.GetUtcNow()));
            }
            else
            {
                store.Delete(_id);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The time is a convenience: failing to keep it must never get in the way of the case.
            _ = ex;
        }
    }

    /// <summary>Stops measuring and forgets the stored time (the case was submitted or the test finished).</summary>
    public void Close()
    {
        _closed = true;
        StopTimer();
        _countdown.Pause();
        if (_started)
        {
            store.Delete(_id);
        }

        IsAvailable = false;
    }

    partial void OnIsCountdownEnabledChanged(bool value)
    {
        if (_initializing || !_started)
        {
            return;
        }

        store.SetCountdownDefault(value);
        if (value)
        {
            // Turning it on halfway does not say what was already behind: only what is still to come.
            _countdown.AcknowledgeCrossed();
            Refresh();
            if (_running && !_closed)
            {
                StartTimer();
            }
        }
        else
        {
            StopTimer();
            TimeUpNotice = null;
        }

        Save();
    }

    partial void OnIsAvailableChanged(bool value) => OnPropertyChanged(nameof(ShowClock));

    partial void OnTimeUpNoticeChanged(string? value) => OnPropertyChanged(nameof(HasTimeUpNotice));

    [RelayCommand]
    private async Task ResetTimeAsync()
    {
        var confirmed = await dialogs.ConfirmAsync(
            PracticalCaseTexts.ResetTimeTitle,
            PracticalCaseTexts.ResetTimeMessage,
            PracticalCaseTexts.ResetTime,
            "Cancelar");
        if (!confirmed || !_started || _closed)
        {
            return;
        }

        _countdown.Reset();
        Refresh();
        Save();
    }

    private void Refresh()
    {
        var remaining = _countdown.Remaining;
        ClockText = PracticalCaseTexts.ClockText(remaining);
        ClockDescription = PracticalCaseTexts.ClockDescription(remaining);
        IsTimeLow = remaining <= LowTime;
        TimeUpNotice = IsCountdownEnabled && _countdown.IsOvertime ? timeUpNotice : null;
    }

    private void StartTimer()
    {
        StopTimer();

        // The timer fires on a thread-pool thread: ticks go back to the context that started the clock (the UI thread
        // in the app) because they change bound properties. Without a context (unit tests) they run inline.
        var context = _context;
        _timer = timeProvider.CreateTimer(
            _ =>
            {
                if (context is null)
                {
                    Tick();
                }
                else
                {
                    context.Post(_ => Tick(), null);
                }
            },
            null,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1));
    }

    private void StopTimer()
    {
        var timer = _timer;
        _timer = null;
        timer?.Dispose();
    }

    private void Tick()
    {
        if (!_running || _closed || !IsCountdownEnabled)
        {
            return;
        }

        Refresh();
        if (_countdown.CheckAnnouncement() is { } text)
        {
            _announce(text);
        }
    }
}
