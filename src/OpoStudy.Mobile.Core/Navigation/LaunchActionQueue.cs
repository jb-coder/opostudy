namespace OpoStudy.Mobile.Core.Navigation;

/// <summary>Action requested from outside the app (the home screen widget) that Home runs once it has loaded.</summary>
public enum LaunchAction
{
    DailySession,
}

/// <summary>Holds one pending <see cref="LaunchAction"/>; it expires after 30 seconds so a stale tap never starts a session later.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Name fixed by spec 0074; it is a single-slot holder, not a collection.")]
public sealed class LaunchActionQueue(TimeProvider time)
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();

    private LaunchAction? _action;

    private DateTimeOffset _requestedAt;

    public void Request(LaunchAction action)
    {
        lock (_gate)
        {
            _action = action;
            _requestedAt = time.GetUtcNow();
        }
    }

    /// <summary>Returns the pending action once; an action older than 30 seconds is dropped.</summary>
    public bool TryTake(out LaunchAction action)
    {
        lock (_gate)
        {
            var pending = _action;
            _action = null;
            if (pending is { } value && time.GetUtcNow() - _requestedAt <= MaxAge)
            {
                action = value;
                return true;
            }

            action = default;
            return false;
        }
    }
}
