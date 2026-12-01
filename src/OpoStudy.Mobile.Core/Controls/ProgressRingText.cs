using System.Globalization;

namespace OpoStudy.Mobile.Core.Controls;

/// <summary>Pure formatting of the <c>ProgressRing</c> control: value clamping, percentage text and screen reader description.</summary>
public static class ProgressRingText
{
    /// <summary>Limits a progress value to the 0 to 1 range; NaN counts as 0.</summary>
    public static double Clamp(double progress) =>
        double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 1);

    /// <summary>Whole percentage of the clamped value, e.g. "40 %".</summary>
    public static string Percentage(double progress) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(Clamp(progress) * 100, MidpointRounding.AwayFromZero)} %");

    /// <summary>Description for the reader: the percentage, preceded by <paramref name="label"/> when there is one.</summary>
    public static string Description(double progress, string? label) =>
        string.IsNullOrWhiteSpace(label) ? Percentage(progress) : $"{label.Trim()}: {Percentage(progress)}";
}
