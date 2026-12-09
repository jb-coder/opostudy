namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary>Applies the crash report preference to the reporter, at startup and when the user changes it.</summary>
public sealed class CrashReportingService(ICrashReporter reporter, ICrashReportSettings settings)
{
    public bool Enabled => settings.Enabled;

    /// <summary>Applies the saved preference. Called once at startup.</summary>
    public void Initialize() => reporter.SetCollectionEnabled(settings.Enabled);

    /// <summary>Saves the preference and applies it.</summary>
    public void SetEnabled(bool enabled)
    {
        settings.Enabled = enabled;
        reporter.SetCollectionEnabled(enabled);
    }
}
