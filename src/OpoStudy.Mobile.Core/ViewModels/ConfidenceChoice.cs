namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// The confidence a user declares when answering (same names as the API enum: <c>Sure</c> / <c>Unsure</c>).
/// <c>null</c> means nothing was marked.
/// </summary>
public static class ConfidenceChoice
{
    public const string Sure = "Sure";

    public const string Unsure = "Unsure";

    /// <summary>Tapping the marked choice clears it; tapping the other one switches to it. Unknown values clear the choice.</summary>
    public static string? Toggle(string? current, string? tapped) =>
        tapped is Sure or Unsure && tapped != current ? tapped : null;
}
