using Android.App;
using Android.Runtime;

using OpoStudy.Mobile.Platforms.Android.Diagnostics;

namespace OpoStudy.Mobile;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
    }

    public override void OnCreate()
    {
        base.OnCreate();
        global::OpoStudy.Mobile.Platforms.Android.Reminders.ReminderNotifications.EnsureChannel(this);
#if !DEBUG
        RegisterCrashHandlers();
#endif
    }

#if !DEBUG
    /// <summary>
    /// Fatal crashes need no handler: the .NET for Android runtime already propagates unhandled .NET exceptions to the
    /// Java default handler (Crashlytics) as JavaProxyThrowable. Forwarding them again from AppDomain.UnhandledException
    /// recorded every crash twice (seen on the emulator). Only unobserved task exceptions, which never crash, are added.
    /// </summary>
    private void RegisterCrashHandlers()
    {
        if (!AndroidCrashReporter.IsFirebaseAvailable(this))
        {
            return;
        }

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            // Same rule as ApiErrorMessages: expected failures (cancellation, network, HTTP, Firebase auth) are not reported.
            if (OpoStudy.Mobile.Core.Api.ApiErrorMessages.IsUnexpected(args.Exception))
            {
                new AndroidCrashReporter().RecordNonFatal(args.Exception);
            }
        };
    }
#endif

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}