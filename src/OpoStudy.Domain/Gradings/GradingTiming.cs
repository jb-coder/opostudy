namespace OpoStudy.Domain.Gradings;

/// <summary>Rules about the time the user spends on a practical case before submitting it.</summary>
public static class GradingTiming
{
    /// <summary>A longer time is considered a measurement error and is not stored.</summary>
    public static readonly TimeSpan MaxTimeSpent = TimeSpan.FromHours(24);

    /// <summary>Normalizes a time in seconds: <c>null</c> stays, above <see cref="MaxTimeSpent"/> becomes <c>null</c>, negative throws.</summary>
    public static int? Normalize(int? seconds)
    {
        if (seconds is null)
        {
            return null;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(seconds.Value);
        return seconds.Value > MaxTimeSpent.TotalSeconds ? null : seconds;
    }
}