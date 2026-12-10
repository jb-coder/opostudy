using System.Globalization;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>The target retentions (percent) the user can pick from, and their texts.</summary>
public static class DesiredRetentionChoices
{
    public const int Recommended = 90;

    public static IReadOnlyList<int> Values { get; } = [80, 85, 90, 95];

    /// <summary>Text of a stored value, e.g. «90 %».</summary>
    public static string Label(int percent) => string.Create(CultureInfo.InvariantCulture, $"{percent} %");

    /// <summary>Text of an option in the picker; the recommended one says so.</summary>
    public static string OptionLabel(int percent) =>
        percent == Recommended ? $"{Label(percent)} (recomendada)" : Label(percent);

    /// <summary>The value of the picker option <paramref name="option"/>, or null if it is not one of them.</summary>
    public static int? FromOptionLabel(string? option) =>
        Values.Cast<int?>().FirstOrDefault(v => OptionLabel(v!.Value) == option);
}
