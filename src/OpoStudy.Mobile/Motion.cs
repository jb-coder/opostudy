namespace OpoStudy.Mobile;

/// <summary>
/// Motion rules of the app (WCAG 2.3.3). Animations only play when the system has them enabled ("Remove animations" off);
/// no information may depend on an animation.
/// </summary>
public static class Motion
{
    /// <summary>Duration of the fade in of a content that replaces the loading state.</summary>
    public const uint FadeInMilliseconds = 150;

    /// <summary>Duration of the value change of <c>ProgressRing</c> and <c>ProgressBar</c>.</summary>
    public const uint ProgressMilliseconds = 200;

    /// <summary>Duration of the flip of a flashcard.</summary>
    public const uint FlipMilliseconds = 200;

    /// <summary>Duration of the fade out of the Android 12+ splash screen once the app is ready.</summary>
    public const uint SplashExitMilliseconds = 200;

    /// <summary>False when the user turned animations off in the system settings.</summary>
    public static bool AnimationsEnabled
    {
        get
        {
#if ANDROID
            // AreAnimatorsEnabled needs API 26; older versions have no "Remove animations" switch for animators.
            return !OperatingSystem.IsAndroidVersionAtLeast(26) || Android.Animation.ValueAnimator.AreAnimatorsEnabled();
#else
            return true;
#endif
        }
    }

    /// <summary>Fades the element in over 150 ms, or shows it at once when animations are off.</summary>
    public static async Task FadeInAsync(VisualElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (!AnimationsEnabled)
        {
            element.Opacity = 1;
            return;
        }

        element.Opacity = 0;
        await element.FadeToAsync(1, FadeInMilliseconds);
    }
}
