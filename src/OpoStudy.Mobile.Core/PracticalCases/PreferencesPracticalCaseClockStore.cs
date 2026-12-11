using System.Globalization;
using System.Text.Json;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Reminders;

namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>
/// <see cref="IPracticalCaseClockStore"/> over <see cref="IPreferencesStore"/>. The keys include the uid so another user
/// of the device never sees the clock. A corrupt value is discarded.
/// </summary>
public sealed class PreferencesPracticalCaseClockStore(IPreferencesStore preferences, IAuthService auth) : IPracticalCaseClockStore
{
    public PracticalCaseClock? Find(Guid id)
    {
        var key = KeyFor(id);
        if (key is null)
        {
            return null;
        }

        var json = preferences.GetString(key);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            var clock = JsonSerializer.Deserialize(json, PracticalCaseDraftJsonContext.Default.PracticalCaseClock);
            if (clock is { ElapsedSeconds: >= 0 })
            {
                return clock;
            }
        }
        catch (JsonException)
        {
            // Falls through to the removal below.
        }

        preferences.Remove(key);
        return null;
    }

    public void Save(Guid id, PracticalCaseClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        if (KeyFor(id) is { } key)
        {
            preferences.SetString(key, JsonSerializer.Serialize(clock, PracticalCaseDraftJsonContext.Default.PracticalCaseClock));
        }
    }

    public void Delete(Guid id)
    {
        if (KeyFor(id) is { } key)
        {
            preferences.Remove(key);
        }
    }

    public bool GetCountdownDefault() =>
        DefaultKey() is { } key && bool.TryParse(preferences.GetString(key), out var enabled) && enabled;

    public void SetCountdownDefault(bool enabled)
    {
        if (DefaultKey() is { } key)
        {
            preferences.SetString(key, enabled ? "true" : "false");
        }
    }

    private string? KeyFor(Guid id) =>
        auth.UserId is { Length: > 0 } uid ? string.Create(CultureInfo.InvariantCulture, $"practical-case-clock:{uid}:{id}") : null;

    private string? DefaultKey() =>
        auth.UserId is { Length: > 0 } uid ? string.Create(CultureInfo.InvariantCulture, $"practical-case-countdown-default:{uid}") : null;
}
