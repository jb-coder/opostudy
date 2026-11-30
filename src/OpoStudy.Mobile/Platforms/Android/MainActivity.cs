using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Util;

using AndroidX.Core.View;

using Google.Android.Material.AppBar;

namespace OpoStudy.Mobile;

// FontScale, Locale and LayoutDirection are handled here instead of recreating the activity: a recreation disposes
// the window's service scope while the Shell navigation stack keeps views from it, and going back then crashes.
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Locale | ConfigChanges.LayoutDirection)]
public class MainActivity : MauiAppCompatActivity
{
    private DisplayMetrics _metrics = new();
    private float _fontScale = 1f;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SnapshotFontMetrics();
        ApplySystemBars();
    }

    protected override void OnResume()
    {
        base.OnResume();
        ApplySystemBars();
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        if (Math.Abs(newConfig.FontScale - _fontScale) > float.Epsilon)
        {
            FontScaleRefresher.Refresh(Window?.DecorView, _metrics, _fontScale);
        }

        SnapshotFontMetrics();
        ApplySystemBars();
    }

    /// <summary>Keeps the metrics in use so the toolbar title can be converted back to sp after a font scale change.</summary>
    private void SnapshotFontMetrics()
    {
        if (Resources is not { DisplayMetrics: { } current, Configuration: { } configuration })
        {
            return;
        }

        var metrics = new DisplayMetrics();
        metrics.SetTo(current);
        _metrics = metrics;
        _fontScale = configuration.FontScale;
    }

    /// <summary>Status bar background = Background token of the current theme; icons contrast with it.</summary>
    private void ApplySystemBars()
    {
        if (Window is not { } window)
        {
            return;
        }

        var isNight = (Resources?.Configuration?.UiMode & UiMode.NightMask) == UiMode.NightYes;
        var background = new Android.Graphics.Color(AndroidX.Core.Content.ContextCompat.GetColor(this, Resource.Color.appBackground));

#pragma warning disable CA1422 // Ignored on API 35+ (edge-to-edge), still needed on older versions.
        window.SetStatusBarColor(background);
        window.SetNavigationBarColor(background);
#pragma warning restore CA1422

        var controller = WindowCompat.GetInsetsController(window, window.DecorView);
        if (controller is not null)
        {
            controller.AppearanceLightStatusBars = !isNight;
            controller.AppearanceLightNavigationBars = !isNight;
        }

        // The Shell app bar (and the status bar area it pads) keeps the colour resolved when it was inflated:
        // repaint it so it follows a theme switch while the app is open.
        window.DecorView.SetBackgroundColor(background);
        if (FindAppBar(window.DecorView) is { } appBar)
        {
            appBar.SetBackgroundColor(background);
        }
    }

    private static AppBarLayout? FindAppBar(Android.Views.View? view)
    {
        if (view is AppBarLayout appBar)
        {
            return appBar;
        }

        if (view is Android.Views.ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                if (FindAppBar(group.GetChildAt(i)) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }
}