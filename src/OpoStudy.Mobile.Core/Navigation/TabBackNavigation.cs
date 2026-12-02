namespace OpoStudy.Mobile.Core.Navigation;

/// <summary>Decides what the Android back button does on the tab bar pages.</summary>
public static class TabBackNavigation
{
    private static readonly string[] OtherTabs = [Routes.Stats, Routes.Settings];

    /// <summary>
    /// True when back must take the user to Home: the current tab is Progress or Settings and it is at its root
    /// (<paramref name="stackDepth"/> is 1). False for Home (back leaves the app), for pages pushed on a tab
    /// (back pops them) and for null, empty or unknown routes (the default Shell behavior applies).
    /// </summary>
    public static bool ShouldGoHome(string? currentTabRoute, int stackDepth) =>
        stackDepth == 1 && currentTabRoute is not null && Array.IndexOf(OtherTabs, currentTabRoute) >= 0;
}