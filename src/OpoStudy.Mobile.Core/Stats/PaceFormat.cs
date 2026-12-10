using System.Globalization;

namespace OpoStudy.Mobile.Core.Stats;

/// <summary>Formats and arithmetic shared by the pace texts of Statistics and of the mock exam result. Pure, no state.</summary>
public static class PaceFormat
{
    /// <summary>Timed answers needed before giving a verdict or a projection (mirrors the domain rule).</summary>
    public const int MinTimedAnswers = 20;

    /// <summary>Whole seconds as the user reads them: <c>48 s</c>, <c>1 min</c>, <c>1 min 12 s</c>.</summary>
    public static string Duration(decimal seconds)
    {
        var total = (int)Math.Round(Math.Max(0m, seconds), MidpointRounding.AwayFromZero);
        var minutes = total / 60;
        var rest = total % 60;
        if (minutes == 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{rest}\u00A0s");
        }

        return rest == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{minutes}\u00A0min")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes}\u00A0min {rest}\u00A0s");
    }

    /// <summary>A minute count with its unit, joined by a non-breaking space so large fonts never split them: <c>12 min</c>.</summary>
    public static string Minutes(int minutes) => string.Create(CultureInfo.InvariantCulture, $"{minutes}\u00A0min");

    /// <summary>Whole milliseconds as <see cref="Duration(decimal)"/>.</summary>
    public static string Duration(int milliseconds) => Duration(milliseconds / 1000m);

    /// <summary>Whole minutes needed to answer <paramref name="questionCount"/> questions at <paramref name="averageSeconds"/> each (rounded like the domain rule: 1 decimal, then whole).</summary>
    public static int ProjectedMinutes(decimal averageSeconds, int questionCount) =>
        (int)Math.Round(Math.Round(averageSeconds * questionCount / 60m, 1, MidpointRounding.AwayFromZero), MidpointRounding.AwayFromZero);
}
