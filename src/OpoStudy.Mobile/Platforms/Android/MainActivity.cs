using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Util;
using Android.Window;

using System.Runtime.Versioning;

using AndroidX.Core.View;

using Google.Android.Material.AppBar;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.ViewModels;
using OpoStudy.Mobile.Platforms.Android.Widgets;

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
        HandleLaunchIntent(Intent, isNewIntent: false, restored: savedInstanceState is not null);
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            SplashScreen.SetOnExitAnimationListener(new SplashExitListener());
        }

        SnapshotFontMetrics();
        ApplySystemBars();
        if (Window?.DecorView?.ViewTreeObserver is { } observer)
        {
            observer.GlobalLayout += OnGlobalLayout;
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleLaunchIntent(intent, isNewIntent: true, restored: false);
    }

    /// <summary>
    /// Reads the widget tap. On a cold start Startup and Home consume the action; with the app open Home is shown only when
    /// nothing is stacked above it, so a quiz in progress is never abandoned.
    /// </summary>
    private static void HandleLaunchIntent(Intent? intent, bool isNewIntent, bool restored)
    {
        if (intent?.GetStringExtra(StudyWidgetProvider.LaunchExtra) is not { } value)
        {
            return;
        }

        intent.RemoveExtra(StudyWidgetProvider.LaunchExtra);

        // Reopening from Recents or after a process death relaunches the original intent: that is not a new tap.
        if (restored || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory))
        {
            return;
        }

        if (value != StudyWidgetProvider.DailySessionValue
            || IPlatformApplication.Current?.Services.GetService<LaunchActionQueue>() is not { } queue)
        {
            return;
        }

        queue.Request(LaunchAction.DailySession);

        // After a process death Android recreates the activity and then delivers the widget intent here while Startup is
        // still restoring the session: Startup then opens Home, which takes the pending action.
        if (!isNewIntent
            || Shell.Current is not { } shell
            || shell.CurrentPage?.BindingContext is StartupViewModel
            || IPlatformApplication.Current?.Services.GetService<IAuthService>() is not { IsSignedIn: true })
        {
            return;
        }

        if (shell.Navigation.NavigationStack.Count > 1)
        {
            queue.TryTake(out _);
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                // Navigating to the route already shown does not raise OnAppearing, so Home is asked to run the action itself.
                if (Shell.Current.CurrentPage?.BindingContext is HomeViewModel home)
                {
                    await home.OnAppearingAsync();
                    return;
                }

                await Shell.Current.GoToAsync(Routes.Root(Routes.Home));
            }
            catch (Exception ex)
            {
                if (IPlatformApplication.Current?.Services.GetService<ILoggerFactory>()?.CreateLogger("StudyWidget") is { } logger)
                {
                    StudyWidgetLog.NavigationFailed(logger, ex, ex.GetType().FullName);
                }

                queue.TryTake(out _);
            }
        });
    }

    protected override void OnDestroy()
    {
        if (Window?.DecorView?.ViewTreeObserver is { IsAlive: true } observer)
        {
            observer.GlobalLayout -= OnGlobalLayout;
        }

        base.OnDestroy();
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
        PaintAppBars(window.DecorView, background);
    }

    // Every pushed Shell page has its own AppBarLayout (hidden pages included), so all of them are repainted.
    private static void PaintAppBars(Android.Views.View? view, Android.Graphics.Color background)
    {
        if (view is AppBarLayout appBar)
        {
            // Skipping equal colours keeps this cheap and avoids invalidating layout from the layout listener.
            if ((appBar.Background as Android.Graphics.Drawables.ColorDrawable)?.Color != background)
            {
                appBar.SetBackgroundColor(background);
            }

            return;
        }

        if (view is Android.Views.ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                PaintAppBars(group.GetChildAt(i), background);
            }
        }
    }

    // Pages behind the current one are not notified of a theme change; repaint their app bars when they show again.
    private void OnGlobalLayout(object? sender, EventArgs e)
    {
        if (Window?.DecorView is not { } decorView)
        {
            return;
        }

        var background = new Android.Graphics.Color(AndroidX.Core.Content.ContextCompat.GetColor(this, Resource.Color.appBackground));
        PaintAppBars(decorView, background);
    }

    /// <summary>
    /// Exit of the Android 12+ splash screen, called as soon as the app draws its first frame (the splash is never held longer):
    /// a short fade out, or an immediate removal when animations are off.
    /// </summary>
    [SupportedOSPlatform("android31.0")]
    private sealed class SplashExitListener : Java.Lang.Object, ISplashScreenOnExitAnimationListener
    {
        public void OnSplashScreenExit(SplashScreenView view)
        {
            if (!Motion.AnimationsEnabled || view.Animate() is not { } animator)
            {
                view.Remove();
                return;
            }

            animator.Alpha(0f)
                .SetDuration(Motion.SplashExitMilliseconds)
                .WithEndAction(new Java.Lang.Runnable(view.Remove))
                .Start();
        }
    }
}