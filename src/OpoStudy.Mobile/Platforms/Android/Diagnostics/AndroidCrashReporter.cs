using Android.Content;

using Firebase;
using Firebase.Crashlytics;

using OpoStudy.Mobile.Core.Diagnostics;

namespace OpoStudy.Mobile.Platforms.Android.Diagnostics;

/// <summary>
/// <see cref="ICrashReporter"/> over Firebase Crashlytics. Without a <c>FirebaseApp</c> (no <c>google-services.json</c>)
/// it behaves like the null reporter and never touches <c>FirebaseCrashlytics.Instance</c>, which would throw.
/// </summary>
public sealed class AndroidCrashReporter : ICrashReporter
{
    /// <summary>Static: <c>MainApplication</c> records from its own instance, and the preference applies process-wide.</summary>
    private static volatile bool _enabled;

    public bool IsAvailable => IsFirebaseAvailable(global::Android.App.Application.Context);

    /// <summary>True when Firebase was initialized from <c>google-services.json</c>.</summary>
    public static bool IsFirebaseAvailable(Context context) => FirebaseApp.GetApps(context).Count > 0;

    public void SetCollectionEnabled(bool enabled)
    {
        if (!IsAvailable)
        {
            return;
        }

        _enabled = enabled;
        var crashlytics = FirebaseCrashlytics.Instance;
        crashlytics.SetCrashlyticsCollectionEnabled(Java.Lang.Boolean.ValueOf(enabled));
        if (!enabled)
        {
            crashlytics.DeleteUnsentReports();
        }
    }

    public void SetUserId(string? userId)
    {
        if (IsAvailable)
        {
            FirebaseCrashlytics.Instance.SetUserId(userId ?? string.Empty);
        }
    }

    public void RecordNonFatal(Exception exception)
    {
        if (!IsAvailable || !_enabled)
        {
            return;
        }

        FirebaseCrashlytics.Instance.RecordException(Java.Lang.Throwable.FromException(exception));
    }
}
