using System.Reflection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Diagnostics;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Widgets;
using OpoStudy.Mobile.Core.Search;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Updates;
using OpoStudy.Mobile.Core.ViewModels;
using OpoStudy.Mobile.Services;
using OpoStudy.Mobile.Views;

using Refit;

namespace OpoStudy.Mobile;

public static class MauiProgram
{
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(15);

    private const string GoogleServicesResource = "google-services.json";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("AtkinsonHyperlegibleNext-Regular.ttf", "AppRegular");
                fonts.AddFont("AtkinsonHyperlegibleNext-Bold.ttf", "AppBold");
                fonts.AddFont("MaterialSymbolsRounded.ttf", "Icons");
            });

#if ANDROID
        ProgressBarTrack.Register();
        ButtonInsets.Register();
        SelectFieldPlatform.Register();
        CollectionItemFocus.Register();
        PasswordEntrySemantics.Register();
        SearchBarTouchTargets.Register();
        SelectableLabelSupport.Register();
#endif

#if DEBUG
        builder.Logging.AddDebug();
        const bool isDebug = true;
#else
        const bool isDebug = false;
#endif

        var services = builder.Services;

        services.AddSingleton(new AppEnvironment(isDebug));
        services.AddSingleton(new ApiOptions(ReadApiBaseAddress()));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(LoadFirebaseOptions());
        services.AddSingleton<ISecureStore, SecureStore>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IScreenReaderAnnouncer, ScreenReaderAnnouncer>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton(Preferences.Default);
        services.AddSingleton<IPreferencesStore, MauiPreferencesStore>();
        services.AddSingleton<IReminderStore, PreferencesReminderStore>();
        services.AddSingleton<ISelectedExamStore, PreferencesSelectedExamStore>();
        services.AddSingleton<ICrashReportSettings, PreferencesCrashReportSettings>();
#if ANDROID && !DEBUG
        services.AddSingleton<ICrashReporter, Platforms.Android.Diagnostics.AndroidCrashReporter>();
#else
        services.AddSingleton<ICrashReporter, NullCrashReporter>();
#endif
        services.AddSingleton<CrashReportingService>();
        services.AddSingleton<IAppInfoProvider, MauiAppInfoProvider>();
        services.AddSingleton<IExternalLinkOpener, MauiExternalLinkOpener>();
        services.AddSingleton<MauiAppLifecycle>();
        services.AddSingleton<IAppLifecycle>(sp => sp.GetRequiredService<MauiAppLifecycle>());
        services.AddSingleton<IAppUpdateService, AppUpdateService>();
        services.AddSingleton<IPracticalCaseDraftStore, PreferencesPracticalCaseDraftStore>();
        services.AddSingleton<IPracticalCaseClockStore, PreferencesPracticalCaseClockStore>();
#if ANDROID
        services.AddSingleton<IReminderScheduler, Platforms.Android.Reminders.AndroidReminderScheduler>();
#else
        services.AddSingleton<IReminderScheduler, NullReminderScheduler>();
#endif
#if ANDROID
        services.AddSingleton<IStudyWidgetUpdater, Platforms.Android.Widgets.AndroidStudyWidgetUpdater>();
#else
        services.AddSingleton<IStudyWidgetUpdater, NullStudyWidgetUpdater>();
#endif
        services.AddSingleton<StudyWidgetService>();
        services.AddSingleton<LaunchActionQueue>();
        services.AddSingleton<ReminderService>();
        services.AddTransient<AuthHeaderHandler>();
#if ANDROID
        services.AddSingleton<IGoogleSignInProvider, Platforms.Android.GoogleSignInProvider>();
#endif
        services.AddHttpClient<IFirebaseAuthClient, FirebaseAuthClient>(client => client.Timeout = ApiTimeout)
#if ANDROID
            .AddHttpMessageHandler(() => new JavaNetworkExceptionHandler())
#endif
            ;

        services.AddRefitGeneratedClient<IOpoStudyApi>(ApiJsonContext.Default)
            .ConfigureHttpClient((sp, client) =>
            {
                client.BaseAddress = sp.GetRequiredService<ApiOptions>().BaseAddress;
                client.Timeout = ApiTimeout;
            })
            .AddHttpMessageHandler<AuthHeaderHandler>()
#if ANDROID
            .AddHttpMessageHandler(() => new JavaNetworkExceptionHandler())
#endif
            ;

        services.AddSingleton(Connectivity.Current);
        services.AddSingleton<INetworkStatus, MauiNetworkStatus>();
        services.AddSingleton<OfflineState>();
        services.AddSingleton(new OfflineDatabaseOptions(Path.Combine(FileSystem.AppDataDirectory, "offline.db3")));
        services.AddSingleton<OfflineDatabase>();
        services.AddSingleton<LocalQuizStore>();
        services.AddSingleton<KnownMistakeStore>();
        services.AddSingleton<DailySessionStore>();
        services.AddSingleton<ISavedQuizSetupStore, SavedQuizSetupStore>();
        services.AddSingleton<IOfflineContentStore, OfflineContentStore>();
        services.AddSingleton<IQuestionNoteSync, QuestionNoteSync>();
        services.AddSingleton<IQuestionNoteStore, QuestionNoteStore>();
        services.AddSingleton<IOfflineQuestionSearch, OfflineQuestionSearch>();
        services.AddSingleton<IQuestionSearchService, QuestionSearchService>();
        services.AddSingleton<IOfflineQuizService, OfflineQuizService>();
        services.AddSingleton<IQuizSyncService, QuizSyncService>();
        services.AddSingleton<OfflineSynchronizer>();
        services.AddSingleton<IOfflineSynchronizer>(sp => sp.GetRequiredService<OfflineSynchronizer>());

        services.AddSingleton<INavigationService, ShellNavigationService>();

        services.AddSingleton<SessionExpiredHandler>();
        // Transient: Android recreates the activity (e.g. back on Home closes it) and every new Window needs a
        // fresh Shell. Reusing one keeps its tab pages bound to the disposed scope of the previous activity.
        services.AddTransient<AppShell>();

        services.AddTransient<StartupViewModel>();
        services.AddTransient<StartupPage>();
        services.AddTransient<UpdateRequiredViewModel>();
        services.AddTransient<UpdateRequiredPage>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginPage>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<RegisterPage>();
        services.AddTransient<ForgotPasswordViewModel>();
        services.AddTransient<ForgotPasswordPage>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<HomePage>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<ExamsViewModel>();
        services.AddTransient<ExamsPage>();
        services.AddTransient<TopicsViewModel>();
        services.AddTransient<TopicsPage>();
        services.AddTransient<CustomQuizViewModel>();
        services.AddTransient<CustomQuizPage>();
        services.AddTransient<QuizViewModel>();
        services.AddTransient<QuizPage>();
        services.AddTransient<FlashcardsViewModel>();
        services.AddTransient<FlashcardsPage>();
        services.AddTransient<PracticalCasesViewModel>();
        services.AddTransient<PracticalCasesPage>();
        services.AddTransient<PracticalCaseViewModel>();
        services.AddTransient<PracticalCasePage>();
        services.AddTransient<ReviewSheetsViewModel>();
        services.AddTransient<ReviewSheetsPage>();
        services.AddTransient<ReviewSheetViewModel>();
        services.AddTransient<ReviewSheetPage>();
        services.AddTransient<GradingViewModel>();
        services.AddTransient<GradingPage>();
        services.AddTransient<GradingsViewModel>();
        services.AddTransient<GradingsPage>();
        services.AddTransient<QuizHistoryViewModel>();
        services.AddTransient<QuizHistoryPage>();
        services.AddTransient<StatsViewModel>();
        services.AddTransient<StatsPage>();
        services.AddTransient<ExamDateViewModel>();
        services.AddTransient<ExamDatePage>();
        services.AddTransient<MockExamsViewModel>();
        services.AddTransient<MockExamsPage>();
        services.AddTransient<MockExamViewModel>();
        services.AddTransient<MockExamPage>();
        services.AddTransient<NoteEditorViewModel>();
        services.AddTransient<NoteEditorPage>();
        services.AddTransient<QuestionNotesViewModel>();
        services.AddTransient<QuestionNotesPage>();
        services.AddTransient<QuestionSearchViewModel>();
        services.AddTransient<QuestionSearchPage>();
#if DEBUG
        services.AddTransient<StyleGuidePage>();
#endif

        var app = builder.Build();

        app.Services.GetRequiredService<CrashReportingService>().Initialize();
        var crashReporter = app.Services.GetRequiredService<ICrashReporter>();
        ApiErrorMessages.UnexpectedErrorObserved += crashReporter.RecordNonFatal;

        // Flushes the offline queue every time the Internet comes back.
        app.Services.GetRequiredService<OfflineSynchronizer>().Start();
        return app;
    }

    /// <summary>Reads the embedded <c>google-services.json</c>; without it the app runs but sign-in reports NOT_CONFIGURED.</summary>
    private static FirebaseOptions LoadFirebaseOptions()
    {
        using var stream = typeof(MauiProgram).Assembly.GetManifestResourceStream(GoogleServicesResource);
        if (stream is null)
        {
            return FirebaseOptions.Empty;
        }

        try
        {
            return GoogleServicesConfig.Parse(stream, AppInfo.PackageName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
        {
            System.Diagnostics.Debug.WriteLine($"google-services.json is not usable: {ex.Message}");
            return FirebaseOptions.Empty;
        }
    }

    private static Uri ReadApiBaseAddress()
    {
        var value = typeof(MauiProgram).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "ApiBaseUrl")?.Value;

        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException(
                "ApiBaseUrl is not configured. Build with -p:ApiBaseUrl=<url> (Release builds have no default).");
        }

        return uri;
    }
}