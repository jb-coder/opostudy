namespace OpoStudy.Mobile.Core.Services;

/// <summary>
/// Measures the time spent on a question. It can be paused (app in the background, another page on top) and resumed;
/// the time paused is not counted. Pausing twice or resuming without a pause does nothing.
/// </summary>
public sealed class QuestionStopwatch(TimeProvider timeProvider)
{
    private TimeSpan _accumulated;
    private long? _startedAt;

    /// <summary>Time measured so far, including the running interval.</summary>
    public TimeSpan Elapsed => _startedAt is { } started ? _accumulated + timeProvider.GetElapsedTime(started) : _accumulated;

    public bool IsRunning => _startedAt is not null;

    /// <summary>Starts from the current <see cref="Elapsed"/> (zero after <see cref="Reset"/>). Does nothing if it is running.</summary>
    public void Start() => _startedAt ??= timeProvider.GetTimestamp();

    /// <summary>Stops counting but keeps the time measured.</summary>
    public void Pause()
    {
        if (_startedAt is { } started)
        {
            _accumulated += timeProvider.GetElapsedTime(started);
            _startedAt = null;
        }
    }

    /// <summary>Continues after a <see cref="Pause"/>. Does nothing if it is running.</summary>
    public void Resume() => Start();

    /// <summary>Stops and clears the time measured.</summary>
    public void Reset()
    {
        _accumulated = TimeSpan.Zero;
        _startedAt = null;
    }

    /// <summary>The milliseconds measured, rounded and capped to <see cref="int.MaxValue"/>.</summary>
    public int ElapsedMilliseconds => ToMilliseconds(Elapsed);

    /// <summary>Converts a duration to the whole milliseconds sent to the API, capped to <see cref="int.MaxValue"/>.</summary>
    public static int ToMilliseconds(TimeSpan time) =>
        (int)Math.Min(Math.Round(time.TotalMilliseconds, MidpointRounding.AwayFromZero), int.MaxValue);
}
