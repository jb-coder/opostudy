using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace OpoStudy.Mobile;

/// <summary>
/// The clear button of the native Android <c>SearchView</c> behind <see cref="SearchBar"/> is 44 dp wide, below the 48 dp minimum
/// touch target of the design system. This raises it to <c>MinTouchTarget</c>. (The text field stays about 47 dp tall inside the
/// 48 dp control because the native plate keeps a few pixels for its underline; the whole control is still 48 dp.)
/// </summary>
internal static class SearchBarTouchTargets
{
    public static void Register() =>
        SearchBarHandler.Mapper.AppendToMapping("TouchTargets", Apply);

    private static void Apply(ISearchBarHandler handler, ISearchBar searchBar)
    {
        var view = handler.PlatformView;
        if (view.FindViewById<Android.Views.View>(Resource.Id.search_close_btn) is { } close)
        {
            var minimum = (int)Math.Ceiling(view.Context!.ToPixels(MinTouchTargetDp()));
            close.SetMinimumWidth(minimum);
            close.SetMinimumHeight(minimum);
        }
    }

    private static double MinTouchTargetDp() =>
        Application.Current?.Resources.TryGetValue("MinTouchTarget", out var value) == true && value is double dp ? dp : 48;
}