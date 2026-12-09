using Microsoft.Extensions.Options;

using OpoStudy.Domain.Common;

namespace OpoStudy.Infrastructure.MockExams;

/// <summary>Settings of the cleanup of unsubmitted mock exams (section <c>MockExamCleanup</c>).</summary>
public sealed class MockExamCleanupOptions
{
    public const string SectionName = "MockExamCleanup";

    /// <summary>Margin after the deadline of an unsubmitted mock exam before it is deleted.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromHours(24);

    /// <summary>How often the cleanup runs.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);
}

/// <summary>Fails the startup when the settings make no sense.</summary>
internal sealed class MockExamCleanupOptionsValidator : IValidateOptions<MockExamCleanupOptions>
{
    private static readonly TimeSpan MaxInterval = TimeSpan.FromDays(1);

    public ValidateOptionsResult Validate(string? name, MockExamCleanupOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();
        if (options.Retention < Limits.MockExamSubmissionGrace)
        {
            errors.Add($"MockExamCleanup:Retention must be at least the submission grace ({Limits.MockExamSubmissionGrace}).");
        }

        // PeriodicTimer throws for periods above ~49 days, which would crash the host after startup.
        if (options.Interval <= TimeSpan.Zero || options.Interval > MaxInterval)
        {
            errors.Add($"MockExamCleanup:Interval must be positive and at most {MaxInterval}.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
