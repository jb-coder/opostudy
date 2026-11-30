using Android.Util;
using Android.Widget;

using Microsoft.Maui.Controls;

using AView = Android.Views.View;
using AViewGroup = Android.Views.ViewGroup;
using Application = Microsoft.Maui.Controls.Application;
using Toolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace OpoStudy.Mobile;

/// <summary>
/// Re-applies text sizes after a system font scale change handled without recreating the activity.
/// Android converts sp to px when a size is set, so views already on screen (and pages kept in the
/// navigation stack) keep the old size until their font is set again.
/// </summary>
internal static class FontScaleRefresher
{
    public static void Refresh(AView? decorView, DisplayMetrics previousMetrics, float previousFontScale)
    {
        if (Application.Current is { } app)
        {
            var visited = new HashSet<IVisualTreeElement>();
            foreach (var window in app.Windows)
            {
                foreach (var page in RootPages(window))
                {
                    RefreshTree(page, visited);
                }
            }
        }

        if (decorView is not null)
        {
            RescaleToolbarTitles(decorView, previousMetrics, previousFontScale);
        }
    }

    /// <summary>The window page plus every page Shell keeps alive: section roots, pushed pages and modals.</summary>
    private static IEnumerable<Page> RootPages(Window window)
    {
        if (window.Page is not { } root)
        {
            yield break;
        }

        yield return root;

        if (root is Shell shell)
        {
            foreach (var item in shell.Items)
            {
                foreach (var section in item.Items)
                {
                    foreach (var content in section.Items)
                    {
                        if (((IShellContentController)content).Page is { } contentPage)
                        {
                            yield return contentPage;
                        }
                    }

                    // The first entry of a section stack is null: it stands for the root content page.
                    foreach (var pushed in section.Stack.OfType<Page>())
                    {
                        yield return pushed;
                    }
                }
            }
        }
        else
        {
            foreach (var pushed in root.Navigation.NavigationStack)
            {
                yield return pushed;
            }
        }

        foreach (var modal in root.Navigation.ModalStack)
        {
            yield return modal;
        }
    }

    private static void RefreshTree(Page page, HashSet<IVisualTreeElement> visited)
    {
        foreach (var element in page.GetVisualTreeDescendants())
        {
            if (!visited.Add(element) || element is not IView { Handler: { } handler } view)
            {
                continue;
            }

            if (element is ITextStyle)
            {
                handler.UpdateValue(nameof(ITextStyle.Font));
            }

            view.InvalidateMeasure();
        }
    }

    /// <summary>The Shell toolbar title is a native TextView sized in sp by its text appearance, outside MAUI.</summary>
    private static void RescaleToolbarTitles(AView view, DisplayMetrics previousMetrics, float previousFontScale)
    {
        if (view is Toolbar toolbar)
        {
            for (var i = 0; i < toolbar.ChildCount; i++)
            {
                if (toolbar.GetChildAt(i) is TextView title)
                {
                    title.SetTextSize(ComplexUnitType.Sp, ToSp(title.TextSize, previousMetrics, previousFontScale));
                }
            }

            return;
        }

        if (view is AViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                if (group.GetChildAt(i) is { } child)
                {
                    RescaleToolbarTitles(child, previousMetrics, previousFontScale);
                }
            }
        }
    }

    /// <summary>Android 14+ scales large text non-linearly, so the inverse conversion must use the platform's.</summary>
    private static float ToSp(float px, DisplayMetrics previousMetrics, float previousFontScale) =>
        OperatingSystem.IsAndroidVersionAtLeast(34)
            ? TypedValue.DeriveDimension(ComplexUnitType.Sp, px, previousMetrics)
            : px / (previousMetrics.Density * previousFontScale);
}