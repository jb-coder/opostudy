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

    /// <summary>
    /// Telemetry must never affect the app: every member swallows any Java or .NET exception on purpose.
    /// </summary>
    public bool IsAvailable
    {
        get
        {
            try
            {
                return IsFirebaseAvailable(global::Android.App.Application.Context);
            }
#pragma warning disable CA1031 // Intentional: a failing telemetry call must never reach the app.
            catch (Exception)
#pragma warning restore CA1031
            {
                return false;
            }
        }
    }

    /// <summary>True when Firebase was initialized from <c>google-services.json</c>.</summary>
    public static bool IsFirebaseAvailable(Context context) => FirebaseApp.GetApps(context).Count > 0;

    public void SetCollectionEnabled(bool enabled)
    {
        try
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
#pragma warning disable CA1031 // Intentional: a failing telemetry call must never reach the app.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    public void SetUserId(string? userId)
    {
        try
        {
            if (IsAvailable)
            {
                FirebaseCrashlytics.Instance.SetUserId(userId ?? string.Empty);
            }
        }
#pragma warning disable CA1031 // Intentional: a failing telemetry call must never reach the app.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    public void RecordNonFatal(Exception exception)
    {
        try
        {
            if (!IsAvailable || !_enabled)
            {
                return;
            }

            FirebaseCrashlytics.Instance.RecordException(Java.Lang.Throwable.FromException(exception));
        }
#pragma warning disable CA1031 // Intentional: a failing telemetry call must never reach the app.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }
}
