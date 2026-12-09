using System.Globalization;

using Microsoft.Extensions.Options;

namespace OpoStudy.Api.Features.SystemInfo;

/// <summary>Minimum and latest app versions published to the installed apps (section <c>AppVersion</c>).</summary>
internal sealed class AppVersionOptions
{
    public const string SectionName = "AppVersion";

    public string MinimumVersion { get; set; } = string.Empty;

    public string LatestVersion { get; set; } = string.Empty;

    public string DownloadUrl { get; set; } = string.Empty;
}

internal sealed class AppVersionOptionsValidator : IValidateOptions<AppVersionOptions>
{
    public ValidateOptionsResult Validate(string? name, AppVersionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();
        var minimum = ParseVersion(options.MinimumVersion);
        var latest = ParseVersion(options.LatestVersion);

        if (minimum is null)
        {
            errors.Add("AppVersion:MinimumVersion must have the format X.Y.Z (non-negative integers, no suffix).");
        }

        if (latest is null)
        {
            errors.Add("AppVersion:LatestVersion must have the format X.Y.Z (non-negative integers, no suffix).");
        }

        if (minimum is not null && latest is not null && minimum > latest)
        {
            errors.Add("AppVersion:MinimumVersion cannot be greater than AppVersion:LatestVersion.");
        }

        if (!Uri.TryCreate(options.DownloadUrl, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
        {
            errors.Add("AppVersion:DownloadUrl must be an absolute https URL.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    /// <summary>Parses exactly three dot-separated non-negative integers; anything else gives null.</summary>
    private static Version? ParseVersion(string? value)
    {
        var parts = value?.Split('.');
        if (parts is not { Length: 3 })
        {
            return null;
        }

        var numbers = new int[3];
        for (var i = 0; i < 3; i++)
        {
            if (parts[i].Length == 0
                || !parts[i].All(char.IsAsciiDigit)
                || !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return null;
            }
        }

        return new Version(numbers[0], numbers[1], numbers[2]);
    }
}
