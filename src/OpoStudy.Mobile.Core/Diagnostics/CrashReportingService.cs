namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary>Applies the crash report preference to the reporter, at startup and when the user changes it.</summary>
public sealed class CrashReportingService(ICrashReporter reporter, ICrashReportSettings settings)
{
    public bool Enabled => settings.Enabled;

    /// <summary>Applies the saved preference. Called once at startup.</summary>
    public void Initialize() => Apply(settings.Enabled);

    /// <summary>Saves the preference and applies it.</summary>
    public void SetEnabled(bool enabled)
    {
        settings.Enabled = enabled;
        Apply(enabled);
    }

    /// <summary>A failing reporter must never affect the app, so its exceptions are ignored.</summary>
    private void Apply(bool enabled)
    {
        try
        {
            reporter.SetCollectionEnabled(enabled);
        }
#pragma warning disable CA1031 // Intentional: a failing crash reporter must never affect the app.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }
}
