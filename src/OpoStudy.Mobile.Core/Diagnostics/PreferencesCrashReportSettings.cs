using OpoStudy.Mobile.Core.Reminders;

namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary><see cref="ICrashReportSettings"/> over <see cref="IPreferencesStore"/>. A corrupt value counts as enabled.</summary>
public sealed class PreferencesCrashReportSettings(IPreferencesStore preferences) : ICrashReportSettings
{
    public const string EnabledKey = "crash_reports.enabled";

    public bool Enabled
    {
        get => !bool.TryParse(preferences.GetString(EnabledKey), out var enabled) || enabled;
        set => preferences.SetString(EnabledKey, value ? "true" : "false");
    }
}
