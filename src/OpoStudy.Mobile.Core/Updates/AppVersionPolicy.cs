namespace OpoStudy.Mobile.Core.Updates;

/// <summary>What the installed app must do about its version.</summary>
public enum UpdateRequirement
{
    /// <summary>Up to date (or unknown): nothing to show.</summary>
    None,

    /// <summary>A newer version exists: show a dismissible notice.</summary>
    Recommended,

    /// <summary>Below the minimum supported version: block the app.</summary>
    Required,
}

/// <summary>Compares the installed version with the minimum and latest ones published by the API.</summary>
public static class AppVersionPolicy
{
    public static UpdateRequirement Evaluate(string? currentVersion, string? minimumVersion, string? latestVersion)
    {
        // An unreadable value must never block the user.
        if (!TryParse(currentVersion, out var current)
            || !TryParse(minimumVersion, out var minimum)
            || !TryParse(latestVersion, out var latest))
        {
            return UpdateRequirement.None;
        }

        if (current < minimum)
        {
            return UpdateRequirement.Required;
        }

        return current < latest ? UpdateRequirement.Recommended : UpdateRequirement.None;
    }

    /// <summary>Parses <c>Major.Minor.Patch</c> ignoring any <c>-pre</c> or <c>+build</c> suffix; missing components count as 0.</summary>
    private static bool TryParse(string? value, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var core = value.Trim();
        var suffix = core.IndexOfAny(['-', '+']);
        if (suffix >= 0)
        {
            core = core[..suffix];
        }

        var parts = core.Split('.');
        if (parts.Length is < 1 or > 3 || parts.Any(p => p.Length == 0 || !p.All(char.IsAsciiDigit)))
        {
            return false;
        }

        var padded = parts.Concat(["0", "0"]).Take(3);
        if (!Version.TryParse(string.Join('.', padded), out var parsed))
        {
            return false;
        }

        version = parsed;
        return true;
    }
}
