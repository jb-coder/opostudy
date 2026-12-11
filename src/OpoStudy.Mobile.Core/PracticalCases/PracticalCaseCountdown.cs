using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>
/// The time spent on a practical case against its estimated duration. It wraps a <see cref="QuestionStopwatch"/> plus the
/// time already spent in earlier visits. It does not know when the app is in the background: its owner pauses and resumes it.
/// </summary>
public sealed class PracticalCaseCountdown(TimeProvider timeProvider)
{
    private static readonly TimeSpan WarningThreshold = TimeSpan.FromMinutes(5);

    private readonly QuestionStopwatch _stopwatch = new(timeProvider);

    private TimeSpan _previous;

    private int _estimatedMinutes;

    private bool _warningDone;

    private bool _endDone;

    public bool IsRunning => _stopwatch.IsRunning;

    /// <summary>Time spent: the previous visits plus what has been measured.</summary>
    public TimeSpan Elapsed => _previous + _stopwatch.Elapsed;

    /// <summary>Time left; negative once the estimated time is over.</summary>
    public TimeSpan Remaining => TimeSpan.FromMinutes(_estimatedMinutes) - Elapsed;

    public bool IsOvertime => Remaining < TimeSpan.Zero;

    /// <summary>Sets the time already spent and the duration. It leaves the stopwatch stopped.</summary>
    public void Start(TimeSpan alreadySpent, int estimatedMinutes)
    {
        _stopwatch.Reset();
        _previous = alreadySpent < TimeSpan.Zero ? TimeSpan.Zero : alreadySpent;
        _estimatedMinutes = Math.Max(0, estimatedMinutes);
        _warningDone = false;
        _endDone = false;
        AcknowledgeCrossed();
    }

    public void Pause() => _stopwatch.Pause();

    public void Resume() => _stopwatch.Resume();

    /// <summary>Sets the time spent to zero, keeping the stopwatch running if it was, and arms the warnings again.</summary>
    public void Reset()
    {
        var wasRunning = _stopwatch.IsRunning;
        _stopwatch.Reset();
        _previous = TimeSpan.Zero;
        _warningDone = false;
        _endDone = false;
        AcknowledgeCrossed();
        if (wasRunning)
        {
            _stopwatch.Start();
        }
    }

    /// <summary>
    /// Marks as done the warnings whose moment already passed (or that do not apply: a case of 5 minutes or less
    /// has no 5-minute warning), so they are not said late. Called when the countdown is shown.
    /// </summary>
    public void AcknowledgeCrossed()
    {
        var remaining = Remaining;
        if (_estimatedMinutes <= WarningThreshold.TotalMinutes || remaining <= WarningThreshold)
        {
            _warningDone = true;
        }

        if (remaining <= TimeSpan.Zero)
        {
            _endDone = true;
        }
    }

    /// <summary>The text of the warning that has just been crossed (5 minutes left, or time up), once each; otherwise <c>null</c>.</summary>
    public string? CheckAnnouncement()
    {
        var remaining = Remaining;
        if (!_endDone && remaining <= TimeSpan.Zero)
        {
            _endDone = true;
            _warningDone = true;
            return PracticalCaseTexts.TimeUp;
        }

        if (!_warningDone && remaining <= WarningThreshold)
        {
            _warningDone = true;
            return PracticalCaseTexts.FiveMinutesLeft;
        }

        return null;
    }
}
