namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary><see cref="ICrashReporter"/> that does nothing (Debug builds, tests and platforms without an implementation).</summary>
public sealed class NullCrashReporter : ICrashReporter
{
    public bool IsAvailable => false;

    public void SetCollectionEnabled(bool enabled)
    {
    }

    public void SetUserId(string? userId)
    {
    }

    public void RecordNonFatal(Exception exception)
    {
    }
}
