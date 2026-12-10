using Microsoft.Extensions.Options;

namespace OpoStudy.Infrastructure.LegalChanges;

/// <summary>Settings of the daily check of legal changes (section <c>LegalChanges</c>).</summary>
public sealed class LegalChangesOptions
{
    public const string SectionName = "LegalChanges";

    /// <summary>When <c>false</c> the Worker never calls the BOE (tests, local environments without Internet).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How often the check runs.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);

    /// <summary>A norm checked more recently than this is not requested again (a Worker restart does not multiply the calls).</summary>
    public TimeSpan MinRecheckAge { get; set; } = TimeSpan.FromHours(20);

    /// <summary>Most BOE requests of one run; the remaining norms wait for the next one.</summary>
    public int MaxRequestsPerRun { get; set; } = 100;

    /// <summary>Pause between two BOE requests.</summary>
    public TimeSpan RequestDelay { get; set; } = TimeSpan.FromSeconds(1);
}

/// <summary>Fails the startup when the settings make no sense.</summary>
internal sealed class LegalChangesOptionsValidator : IValidateOptions<LegalChangesOptions>
{
    private static readonly TimeSpan MaxInterval = TimeSpan.FromDays(1);
    private static readonly TimeSpan MinRequestDelay = TimeSpan.FromSeconds(1);

    public ValidateOptionsResult Validate(string? name, LegalChangesOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        // PeriodicTimer throws for periods above ~49 days, which would crash the host after startup.
        if (options.Interval <= TimeSpan.Zero || options.Interval > MaxInterval)
        {
            errors.Add($"LegalChanges:Interval must be positive and at most {MaxInterval}.");
        }

        if (options.MinRecheckAge < TimeSpan.Zero)
        {
            errors.Add("LegalChanges:MinRecheckAge cannot be negative.");
        }

        if (options.MaxRequestsPerRun is < 1 or > 500)
        {
            errors.Add("LegalChanges:MaxRequestsPerRun must be between 1 and 500.");
        }

        if (options.RequestDelay < MinRequestDelay)
        {
            errors.Add($"LegalChanges:RequestDelay must be at least {MinRequestDelay} to be polite with the BOE.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
