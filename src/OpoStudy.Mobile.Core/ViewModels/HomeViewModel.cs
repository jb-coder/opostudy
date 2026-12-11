using System.Globalization;
using System.Net;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.DailySessions;
using OpoStudy.Mobile.Core.Flashcards;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.StudyPlans;
using OpoStudy.Mobile.Core.Updates;
using OpoStudy.Mobile.Core.Widgets;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Home screen: daily goal, streak, level, unfinished quiz and "Estudiar hoy" cards.</summary>
public sealed partial class HomeViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IAuthService auth,
    ISelectedExamStore selectedExams,
    IDialogService dialogs,
    TimeProvider time,
    ReminderService reminders,
    StudyWidgetService widget,
    LaunchActionQueue launchActions,
    IOfflineQuizService offlineQuizzes,
    IOfflineSynchronizer synchronizer,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    IAppUpdateService updates,
    IExternalLinkOpener linkOpener,
    ILogger<HomeViewModel> logger) : OfflineAwareViewModel(offlineState, announcer)
{
    /// <summary>Account the displayed state was loaded for.</summary>
    private string? _loadedUserId;

    [ObservableProperty]
    public partial string? ApiVersion { get; set; }

    /// <summary>Non-blocking notice shown when a quiz made offline was discarded by the server; it goes away on the next refresh.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDiscardedNotice))]
    public partial string? DiscardedNotice { get; set; }

    public bool HasDiscardedNotice => DiscardedNotice is not null;

    /// <summary>Whether the "new version" notice is shown (read from the update service each time Home appears).</summary>
    [ObservableProperty]
    public partial bool ShowUpdateNotice { get; set; }

    public string UpdateNoticeText => $"Hay una versión nueva de OpoStudy ({updates.LatestVersion}).";

    [RelayCommand]
    private async Task DownloadUpdateAsync()
    {
        if (updates.DownloadUrl is not { } url)
        {
            return;
        }

        try
        {
            await linkOpener.OpenAsync(url);
        }
        catch (Exception ex)
        {
            LogOpenUpdateLinkFailed(ex, ex.GetType().FullName);
            ErrorMessage = "No se ha podido abrir el enlace de descarga.";
        }
    }

    [RelayCommand]
    private void DismissUpdateNotice()
    {
        updates.DismissUpdateNotice();
        ShowUpdateNotice = false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open the update link ({ExceptionType})")]
    private partial void LogOpenUpdateLinkFailed(Exception exception, string? exceptionType);

    partial void OnDiscardedNoticeChanged(string? value) => Announce(value);

    partial void OnLevelErrorMessageChanged(string? value) => Announce(value);

    partial void OnBuyFreezeErrorMessageChanged(string? value) => Announce(value);

    partial void OnDailySessionErrorMessageChanged(string? value) => Announce(value);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStreak))]
    [NotifyPropertyChangedFor(nameof(StreakDescription))]
    public partial StreakResponse? Streak { get; set; }

    [ObservableProperty]
    public partial string GoalProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double GoalProgress { get; set; }

    [ObservableProperty]
    public partial string StreakText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LongestStreakText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasKeepStreakText))]
    public partial string KeepStreakText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FreezesText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BuyFreezeText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFreezesNotice))]
    public partial string FreezesNotice { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSpendableXpText))]
    public partial string SpendableXpText { get; set; } = string.Empty;

    public bool HasFreezesNotice => FreezesNotice.Length > 0;

    public bool HasSpendableXpText => SpendableXpText.Length > 0;

    [ObservableProperty]
    public partial IReadOnlyList<DayDot> Dots { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLevel))]
    public partial LevelResponse? Level { get; set; }

    [ObservableProperty]
    public partial string LevelTitleText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double LevelProgress { get; set; }

    [ObservableProperty]
    public partial string LevelDetailText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string XpTodayText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLevelError))]
    public partial string? LevelErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBuyFreezeError))]
    public partial string? BuyFreezeErrorMessage { get; set; }

    /// <summary>Whether the daily goal card shows a streak freeze purchase error.</summary>
    public bool HasBuyFreezeError => BuyFreezeErrorMessage is not null;

    /// <summary>Whether the level card has data to show.</summary>
    public bool HasLevel => Level is not null;

    public bool HasLevelError => LevelErrorMessage is not null;

    /// <summary>Whether the daily goal card has data to show.</summary>
    public bool HasStreak => Streak is not null;

    /// <summary>Full description of the streak chip for the screen reader, e.g. "Racha de 5 días". Empty until the streak loads.</summary>
    public string StreakDescription => Streak is { } streak ? DailyGoalCard.StreakDescription(streak.CurrentStreak) : string.Empty;

    /// <summary>Text of the main button: continue the unfinished quiz, or start a new one.</summary>
    public string PrimaryActionText => HasUnfinishedQuiz ? "Continuar test" : "Hacer un test";

    /// <summary>Name of the exam the user picked (header caption); null until one is picked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedExam))]
    public partial string? SelectedExamName { get; set; }

    public bool HasSelectedExam => SelectedExamName is not null;

    public bool HasKeepStreakText => KeepStreakText.Length > 0;

    public override async Task OnAppearingAsync()
    {
        await LoadOnAppearingAsync();

        // A tap on the home screen widget asks for the daily session once Home has loaded; any other case drops it.
        if (launchActions.TryTake(out var action)
            && action == LaunchAction.DailySession
            && auth.UserId is not null
            && HasSelectedExam
            && StartDailySessionCommand.CanExecute(null))
        {
            await StartDailySessionCommand.ExecuteAsync(null);
        }
    }

    private async Task LoadOnAppearingAsync()
    {
        ListenToOfflineState();
        ShowUpdateNotice = updates.ShouldShowUpdateNotice;
        OnPropertyChanged(nameof(UpdateNoticeText));

        // The page is cached by Shell: another account must not see the previous one's data while loading.
        if (auth.UserId != _loadedUserId)
        {
            ResetForNewUser();
        }

        _loadedUserId = auth.UserId;

        // Read on every appearance: the exam can change in Settings.
        SelectedExamName = auth.UserId is { } userId ? selectedExams.Find(userId)?.ExamName : null;
        synchronizer.ReconnectSynced -= OnReconnectSynced;
        synchronizer.ReconnectSynced += OnReconnectSynced;

        if (ApiVersion is not null)
        {
            // Already loaded: only the daily goal card can change while away (e.g. after a quiz).
            if (!IsBusy)
            {
                // Answers given offline must reach the server before the streak and the level are read.
                await synchronizer.SyncAsync(CancellationToken.None);
                ShowDiscardedNotice();
                await LoadStreakAsync(CancellationToken.None);
                await LoadLevelAsync(CancellationToken.None);
                await LoadUnfinishedQuizAsync(CancellationToken.None);
                await LoadStudyPlanAsync(CancellationToken.None);
                await LoadDailySessionAsync(CancellationToken.None);
            }

            return;
        }

        if (RefreshCommand.CanExecute(null))
        {
            await RefreshCommand.ExecuteAsync(null);
        }
    }

    /// <summary>Drops everything loaded for the previous account, so the next load starts from the first-load state.</summary>
    private void ResetForNewUser()
    {
        // Responses still in flight for the previous account are discarded.
        _streakVersion++;
        _levelVersion++;
        _quizVersion++;
        _dailySessionVersion++;
        _studyPlanVersion++;

        ApiVersion = null;
        ErrorMessage = null;
        DiscardedNotice = null;

        Streak = null;
        GoalProgressText = string.Empty;
        GoalProgress = 0;
        StreakText = string.Empty;
        LongestStreakText = string.Empty;
        KeepStreakText = string.Empty;
        FreezesText = string.Empty;
        BuyFreezeText = string.Empty;
        FreezesNotice = string.Empty;
        BuyFreezeErrorMessage = null;
        Dots = [];

        Level = null;
        LevelTitleText = string.Empty;
        LevelProgress = 0;
        LevelDetailText = string.Empty;
        XpTodayText = string.Empty;
        SpendableXpText = string.Empty;
        LevelErrorMessage = null;

        _unfinishedQuizId = Guid.Empty;
        HasUnfinishedQuiz = false;
        UnfinishedQuizTitle = string.Empty;
        UnfinishedQuizProgressText = string.Empty;

        ApplyDailySession(null);
        ApplyStudyPlan(null, null);
        DailySessionErrorMessage = null;
        BuyStreakFreezeCommand.NotifyCanExecuteChanged();
    }

    public override void OnDisappearing()
    {
        synchronizer.ReconnectSynced -= OnReconnectSynced;
        base.OnDisappearing();
    }

    /// <summary>The connection came back and the queue was flushed: reload the goal, streak and level the server recomputed.</summary>
    private void OnReconnectSynced(object? sender, EventArgs e)
    {
        _ = ReloadAfterReconnectAsync();
    }

    /// <summary>Fire-and-forget from an event: it must never throw, or the exception would go unobserved.</summary>
    private async Task ReloadAfterReconnectAsync()
    {
        try
        {
            if (RefreshCommand.CanExecute(null))
            {
                await RefreshCommand.ExecuteAsync(null);
            }
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
        }
    }

    /// <summary>Shows the quizzes discarded since the last refresh (none clears the notice).</summary>
    private void ShowDiscardedNotice() => DiscardedNotice = OfflineState.DiscardedNotice(OfflineState.TakeDiscardedQuizzes());

    protected override void OnBusyChanged()
    {
        RefreshCommand.NotifyCanExecuteChanged();
        BuyStreakFreezeCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;
        BuyFreezeErrorMessage = null;
        try
        {
            var response = await api.GetVersionAsync(cancellationToken);
            ApiVersion = response.Version;
            OfflineState.ReportSuccess();

            var me = await api.GetMeAsync(cancellationToken);

            await SyncTimeZoneAsync(me.TimeZone, cancellationToken);
            await synchronizer.SyncAsync(cancellationToken);
            ShowDiscardedNotice();

            // The plan and the session never throw and do not depend on the rest: they load alongside them.
            var studyPlan = LoadStudyPlanAsync(cancellationToken);
            var dailySession = LoadDailySessionAsync(cancellationToken);
            await LoadStreakAsync(cancellationToken);
            await LoadLevelAsync(cancellationToken);
            await LoadUnfinishedQuizAsync(cancellationToken);
            await studyPlan;
            await dailySession;
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            if (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
            {
                OfflineState.ReportConnectivityFailure();

                // The "unfinished quiz" card can still come from the local database.
                await LoadUnfinishedQuizAsync(cancellationToken);
                await LoadDailySessionAsync(cancellationToken);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Sends the device time zone when it differs from the profile one. Failures are only logged.</summary>
    private async Task SyncTimeZoneAsync(string profileTimeZone, CancellationToken cancellationToken)
    {
        var deviceTimeZone = time.LocalTimeZone.Id;
        if (string.Equals(profileTimeZone, deviceTimeZone, StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            await api.UpdateTimeZoneAsync(new UpdateTimeZoneRequest(deviceTimeZone), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogTimeZoneSyncFailed(ex, ex.GetType().FullName);
        }
    }

    /// <summary>Bumped by every streak load or goal change, so a slower, older response never overwrites a newer one.</summary>
    private int _streakVersion;

    /// <summary>Loads the daily goal card. Failures are only logged: the card stays hidden or stale.</summary>
    private async Task LoadStreakAsync(CancellationToken cancellationToken)
    {
        var version = ++_streakVersion;
        try
        {
            var streak = await api.GetStreakAsync(cancellationToken);
            OfflineState.ReportSuccess();

            // A newer load or a goal change finished first: this response is stale.
            if (version == _streakVersion)
            {
                ApplyStreak(streak);
                reminders.OnSignedIn();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogStreakFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
        }
    }

    /// <summary>Bumped by every level load, so a slower, older response never overwrites a newer one.</summary>
    private int _levelVersion;

    /// <summary>Loads the level card. A failure only shows an error on that card; the daily goal card is not affected.</summary>
    private async Task LoadLevelAsync(CancellationToken cancellationToken)
    {
        var version = ++_levelVersion;
        try
        {
            var level = await api.GetLevelAsync(cancellationToken);
            OfflineState.ReportSuccess();
            if (version == _levelVersion)
            {
                Level = level;
                LevelTitleText = LevelCard.TitleText(level);
                LevelProgress = LevelCard.ProgressFraction(level);
                LevelDetailText = LevelCard.DetailText(level);
                XpTodayText = LevelCard.TodayText(level);
                SpendableXpText = LevelCard.SpendableText(level);
                RefreshBuyFreeze();
                LevelErrorMessage = null;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLevelFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
            if (version == _levelVersion)
            {
                LevelErrorMessage = ApiErrorMessages.From(ex);
            }
        }
    }

    /// <summary>Bumped by every load, so a slower, older response never overwrites a newer one.</summary>
    private int _quizVersion;

    private Guid _unfinishedQuizId;

    /// <summary>Whether there is an unfinished quiz to continue (the main button changes).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrimaryActionText))]
    public partial bool HasUnfinishedQuiz { get; set; }

    [ObservableProperty]
    public partial string UnfinishedQuizTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnfinishedQuizProgressText { get; set; } = string.Empty;

    /// <summary>
    /// Loads the most recent quiz and shows it only if it is started and not finished. The local quiz is used when the
    /// server cannot be reached or when it is more recent. Failures hide the card.
    /// </summary>
    private async Task LoadUnfinishedQuizAsync(CancellationToken cancellationToken)
    {
        var version = ++_quizVersion;
        QuizSummaryResponse? latest = null;
        var serverUnreachable = false;
        try
        {
            var quizzes = await api.GetQuizzesAsync(0, 1, cancellationToken);
            latest = quizzes.Count > 0 ? quizzes[0] : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogQuizzesFailed(ex, ex.GetType().FullName);
            serverUnreachable = ConnectivityErrors.IsConnectivityError(ex, cancellationToken);
            ReportIfConnectivity(ex, cancellationToken);
        }

        var local = await FindLocalUnfinishedQuizAsync(cancellationToken);
        if (version != _quizVersion)
        {
            return;
        }

        if (local is { } found && (serverUnreachable || latest is null || found.Quiz.StartedAt > latest.StartedAt))
        {
            _unfinishedQuizId = found.Quiz.Id;
            UnfinishedQuizTitle = found.Quiz.Title;
            UnfinishedQuizProgressText = AnsweredText(found.Answered, found.Quiz.QuestionIds.Count);
            HasUnfinishedQuiz = true;
            return;
        }

        if (latest is not { FinishedAt: null } || latest.CorrectCount + latest.IncorrectCount == 0)
        {
            HasUnfinishedQuiz = false;
            return;
        }

        _unfinishedQuizId = latest.Id;
        UnfinishedQuizTitle = QuizTitles.For(latest);
        UnfinishedQuizProgressText = AnsweredText(latest.CorrectCount + latest.IncorrectCount, latest.QuestionCount);
        HasUnfinishedQuiz = true;
    }

    private static string AnsweredText(int answered, int total) =>
        string.Create(CultureInfo.InvariantCulture, $"{answered} de {total} respondidas");

    /// <summary>The latest unfinished local quiz, only if it already has answers. Failures give null.</summary>
    private async Task<(LocalQuiz Quiz, int Answered)?> FindLocalUnfinishedQuizAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (await offlineQuizzes.GetLatestUnfinishedAsync(cancellationToken) is not { } quiz
                || await offlineQuizzes.GetAsync(quiz.Id, cancellationToken) is not { } full)
            {
                return null;
            }

            var answered = full.CorrectCount + full.IncorrectCount;
            return answered > 0 ? (quiz, answered) : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLocalQuizFailed(ex, ex.GetType().FullName);
            return null;
        }
    }

    /// <summary>Bumped by every study plan load, so a slower, older response never overwrites a newer one.</summary>
    private int _studyPlanVersion;

    private Guid _planExamId;

    private string _planExamName = string.Empty;

    private DateOnly? _planExamDate;

    private DateOnly _planToday;

    /// <summary>Whether the "Tu examen" card is shown: only when the plan loaded.</summary>
    [ObservableProperty]
    public partial bool HasStudyPlan { get; set; }

    /// <summary>Whether the exam has a date (otherwise the card invites the user to set one).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoExamDate))]
    public partial bool HasExamDate { get; set; }

    public bool HasNoExamDate => !HasExamDate;

    [ObservableProperty]
    public partial string ExamCountdownText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExamGoalText))]
    public partial string ExamGoalText { get; set; } = string.Empty;

    public bool HasExamGoalText => ExamGoalText.Length > 0;

    /// <summary>Text of the card button: "Poner fecha" without date, "Cambiar fecha" with one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExamDateButton))]
    public partial string ExamDateButtonText { get; set; } = string.Empty;

    public bool HasExamDateButton => ExamDateButtonText.Length > 0;

    /// <summary>
    /// Loads the study plan of the selected exam. It never throws: without a selected exam, offline or on any failure the
    /// card stays hidden (the failure is only logged).
    /// </summary>
    private async Task LoadStudyPlanAsync(CancellationToken cancellationToken)
    {
        var version = ++_studyPlanVersion;
        var selected = auth.UserId is { } userId ? selectedExams.Find(userId) : null;
        if (selected is null)
        {
            ApplyStudyPlan(null, null);
            return;
        }

        try
        {
            var plan = await api.GetStudyPlanAsync(selected.ExamId, cancellationToken);
            OfflineState.ReportSuccess();
            if (version == _studyPlanVersion)
            {
                ApplyStudyPlan(plan, selected);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogStudyPlanFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
            if (version == _studyPlanVersion)
            {
                ApplyStudyPlan(null, null);
            }
        }
    }

    private void ApplyStudyPlan(StudyPlanResponse? plan, SelectedExam? exam)
    {
        HasStudyPlan = plan is not null;
        _planExamId = exam?.ExamId ?? Guid.Empty;
        _planExamName = exam?.ExamName ?? string.Empty;
        _planExamDate = plan?.ExamDate;
        _planToday = plan?.Today ?? default;
        HasExamDate = plan?.ExamDate is not null;

        var countdown = plan is null ? null : StudyPlanTexts.Countdown(plan.DaysLeft);
        var goal = plan is null ? null : StudyPlanTexts.Goal(plan);
        ExamCountdownText = countdown ?? string.Empty;
        ExamGoalText = goal ?? string.Empty;
        ExamDateButtonText = plan is null ? string.Empty
            : plan.ExamDate is null ? StudyPlanTexts.SetDate
            : StudyPlanTexts.ChangeDate;
    }

    [RelayCommand]
    private Task OpenExamDateAsync()
    {
        if (_planExamId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        var parameters = new Dictionary<string, object>
        {
            [QueryKeys.ExamId] = _planExamId,
            [QueryKeys.ExamName] = _planExamName,
        };
        if (_planToday != default)
        {
            parameters[QueryKeys.Today] = _planToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (_planExamDate is { } date)
        {
            parameters[QueryKeys.ExamDate] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return navigation.GoToAsync(Routes.ExamDate, parameters);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the study plan ({ExceptionType})")]
    private partial void LogStudyPlanFailed(Exception exception, string? exceptionType);

    /// <summary>Bumped by every "Estudiar hoy" load, so a slower, older response never overwrites a newer one.</summary>
    private int _dailySessionVersion;

    private Guid _dailySessionExamId;

    /// <summary>Whether the "Estudiar hoy" card is shown: only when the session has questions.</summary>
    [ObservableProperty]
    public partial bool HasDailySession { get; set; }

    [ObservableProperty]
    public partial string DailySessionCountText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDailySessionBreakdown))]
    public partial string DailySessionBreakdownText { get; set; } = string.Empty;

    public bool HasDailySessionBreakdown => DailySessionBreakdownText.Length > 0;

    /// <summary>One sentence with the whole card for the screen reader.</summary>
    [ObservableProperty]
    public partial string DailySessionDescription { get; set; } = string.Empty;

    /// <summary>Whether today's goal is met (the card adds a line saying another session is possible).</summary>
    [ObservableProperty]
    public partial bool IsDailySessionGoalMet { get; set; }

    /// <summary>False while the session quiz is being created, so the button cannot be pressed twice.</summary>
    [ObservableProperty]
    public partial bool IsDailySessionEnabled { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDailySessionError))]
    public partial string? DailySessionErrorMessage { get; set; }

    public bool HasDailySessionError => DailySessionErrorMessage is not null;

    /// <summary>Spaced reviews due in the session shown (they can be reviewed as flashcards).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowFlashcardsButton))]
    [NotifyPropertyChangedFor(nameof(FlashcardsButtonText))]
    public partial int DailySessionDueCount { get; set; }

    /// <summary>The flashcards button of the card: only with reviews due and a connection (flashcards need the server).</summary>
    public bool ShowFlashcardsButton => HasDailySession && DailySessionDueCount > 0 && !OfflineState.IsOffline;

    public string FlashcardsButtonText => FlashcardTexts.DueButton(DailySessionDueCount);

    partial void OnHasDailySessionChanged(bool value) => OnPropertyChanged(nameof(ShowFlashcardsButton));

    protected override void RaiseOfflineChanged()
    {
        base.RaiseOfflineChanged();
        OnPropertyChanged(nameof(ShowFlashcardsButton));
    }

    /// <summary>
    /// Loads the "Estudiar hoy" card of the selected exam. It never throws: without a selected exam or on any failure the card
    /// stays hidden (the failure is only logged). When the server cannot be reached it comes from the local copy.
    /// </summary>
    private async Task LoadDailySessionAsync(CancellationToken cancellationToken)
    {
        var version = ++_dailySessionVersion;
        var selected = auth.UserId is { } userId ? selectedExams.Find(userId) : null;
        if (selected is null)
        {
            ApplyDailySession(null);
            return;
        }

        DailySessionResponse? session;
        if (OfflineState.IsOffline)
        {
            session = await ReadOfflineDailySessionAsync(selected.ExamId, cancellationToken);
            if (version == _dailySessionVersion)
            {
                _dailySessionExamId = selected.ExamId;
                ApplyDailySession(session);
            }

            return;
        }

        try
        {
            session = await api.GetDailySessionAsync(selected.ExamId, cancellationToken);
            OfflineState.ReportSuccess();
            await SaveDailySessionCopyAsync(selected.ExamId, session, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogDailySessionFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
            session = ConnectivityErrors.IsConnectivityError(ex, cancellationToken)
                ? await ReadOfflineDailySessionAsync(selected.ExamId, cancellationToken)
                : null;
        }

        if (version == _dailySessionVersion)
        {
            _dailySessionExamId = selected.ExamId;
            ApplyDailySession(session);
        }
    }

    /// <summary>Keeps the preview as the offline copy. A failure is only logged.</summary>
    private async Task SaveDailySessionCopyAsync(Guid examId, DailySessionResponse session, CancellationToken cancellationToken)
    {
        try
        {
            await offlineQuizzes.SaveDailySessionAsync(examId, session, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogDailySessionCopyFailed(ex, ex.GetType().FullName);
        }
    }

    /// <summary>The session built from the local copy, or null without copy or on failure.</summary>
    private async Task<DailySessionResponse?> ReadOfflineDailySessionAsync(Guid examId, CancellationToken cancellationToken)
    {
        try
        {
            return await offlineQuizzes.GetDailySessionAsync(examId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogDailySessionCopyFailed(ex, ex.GetType().FullName);
            return null;
        }
    }

    private void ApplyDailySession(DailySessionResponse? session)
    {
        var visible = session is { QuestionCount: > 0 };
        HasDailySession = visible;
        DailySessionCountText = visible ? DailySessionTexts.QuestionCount(session!.QuestionCount) : string.Empty;
        DailySessionBreakdownText = visible ? DailySessionTexts.Breakdown(session!) : string.Empty;
        DailySessionDescription = visible ? DailySessionTexts.Description(session!) : string.Empty;
        if (session is not null)
        {
            widget.SaveDueReviews(session.ExamId, session.DueCount);
        }

        IsDailySessionGoalMet = visible && session!.GoalMetToday;
        DailySessionDueCount = visible ? session!.DueCount : 0;
        if (!visible)
        {
            DailySessionErrorMessage = null;
        }
    }

    [RelayCommand(CanExecute = nameof(IsDailySessionEnabled))]
    private async Task StartDailySessionAsync(CancellationToken cancellationToken)
    {
        // ExecuteAsync does not check CanExecute and a second call would start its own body: guard here.
        if (_dailySessionExamId == Guid.Empty || !IsDailySessionEnabled)
        {
            return;
        }

        var examId = _dailySessionExamId;
        IsDailySessionEnabled = false;
        DailySessionErrorMessage = null;
        try
        {
            QuizResponse quiz;
            if (OfflineState.IsOffline)
            {
                quiz = await offlineQuizzes.CreateDailySessionAsync(examId, cancellationToken);
            }
            else
            {
                try
                {
                    quiz = await api.CreateDailySessionAsync(examId, cancellationToken);
                    OfflineState.ReportSuccess();
                }
                catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    LogDailySessionCreateFailed(ex, ex.GetType().FullName);
                    OfflineState.ReportConnectivityFailure();
                    quiz = await offlineQuizzes.CreateDailySessionAsync(examId, cancellationToken);
                }
            }

            await navigation.GoToAsync(
                Routes.Quiz,
                new Dictionary<string, object> { [QueryKeys.QuizId] = quiz.Id, [QueryKeys.QuizTitle] = QuizTitles.DailySession });
        }
        catch (OfflineQuizException ex)
        {
            DailySessionErrorMessage = ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogDailySessionCreateFailed(ex, ex.GetType().FullName);
            var message = ApiErrorMessages.From(ex);
            if (ex is Refit.ApiException { StatusCode: HttpStatusCode.UnprocessableEntity })
            {
                // The preview was stale: reload it (this may hide the card).
                await LoadDailySessionAsync(cancellationToken);
            }

            DailySessionErrorMessage = message;
        }
        finally
        {
            IsDailySessionEnabled = true;
        }
    }

    /// <summary>Opens the reviews due today as flashcards (the most overdue first).</summary>
    [RelayCommand]
    private async Task OpenFlashcardsAsync()
    {
        if (_dailySessionExamId == Guid.Empty || !ShowFlashcardsButton)
        {
            return;
        }

        DailySessionErrorMessage = null;
        await navigation.GoToAsync(
            Routes.Flashcards,
            new Dictionary<string, object>
            {
                [QueryKeys.ExamId] = _dailySessionExamId,
                [QueryKeys.FlashcardSource] = FlashcardSource.Due,
                [QueryKeys.FlashcardCount] = Math.Min(DailySessionDueCount, FlashcardTexts.MaxDeckSize),
                [QueryKeys.QuizTitle] = FlashcardTexts.DueTodayTitle,
            });
    }

    partial void OnIsDailySessionEnabledChanged(bool value) => StartDailySessionCommand.NotifyCanExecuteChanged();

    private void ReportIfConnectivity(Exception exception, CancellationToken cancellationToken)
    {
        if (ConnectivityErrors.IsConnectivityError(exception, cancellationToken))
        {
            OfflineState.ReportConnectivityFailure();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the local quiz ({ExceptionType})")]
    private partial void LogLocalQuizFailed(Exception exception, string? exceptionType);

    [RelayCommand]
    private Task ContinueQuizAsync() =>
        navigation.GoToAsync(
            Routes.Quiz,
            new Dictionary<string, object> { [QueryKeys.QuizId] = _unfinishedQuizId, [QueryKeys.QuizTitle] = UnfinishedQuizTitle });

    private void ApplyStreak(StreakResponse streak)
    {
        Streak = streak;
        reminders.UpdateFromStreak(streak);
        GoalProgressText = DailyGoalCard.ProgressText(streak);
        GoalProgress = DailyGoalCard.ProgressFraction(streak);
        StreakText = DailyGoalCard.StreakText(streak.CurrentStreak);
        LongestStreakText = DailyGoalCard.LongestText(streak.LongestStreak);
        KeepStreakText = DailyGoalCard.KeepStreakText(streak);
        Dots = DailyGoalCard.Dots(streak);
        FreezesText = DailyGoalCard.FreezesText(streak);
        FreezesNotice = DailyGoalCard.FreezesUsedNotice(streak);
        RefreshBuyFreeze();
    }

    private void RefreshBuyFreeze()
    {
        if (Streak is { } streak)
        {
            BuyFreezeText = DailyGoalCard.BuyFreezeButtonText(streak, Level);
        }

        BuyStreakFreezeCommand.NotifyCanExecuteChanged();
    }

    private bool CanBuyStreakFreeze() => !IsBusy && Streak is { } streak && DailyGoalCard.CanBuyFreeze(streak, Level);

    [RelayCommand(CanExecute = nameof(CanBuyStreakFreeze))]
    private async Task BuyStreakFreezeAsync(CancellationToken cancellationToken)
    {
        if (Streak is not { } current)
        {
            return;
        }

        var confirmed = await dialogs.ConfirmAsync(
            "Comprar protector",
            DailyGoalCard.BuyFreezeConfirmText(current),
            "Comprar",
            "Cancelar");
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        BuyFreezeErrorMessage = null;
        try
        {
            var streak = await api.BuyStreakFreezeAsync(cancellationToken);
            _streakVersion++;
            ApplyStreak(streak);
            await LoadLevelAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            LogBuyFreezeFailed(ex, ex.GetType().FullName);
            BuyFreezeErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Main button of the hero card: continues the unfinished quiz if there is one, otherwise starts a new one.</summary>
    [RelayCommand]
    private Task PrimaryActionAsync() => HasUnfinishedQuiz ? ContinueQuizAsync() : StartQuizAsync();

    [RelayCommand]
    private Task StartQuizAsync()
    {
        if (auth.UserId is { } userId && selectedExams.Find(userId) is { } selected)
        {
            return navigation.GoToAsync(
                Routes.Topics,
                new Dictionary<string, object> { [QueryKeys.ExamId] = selected.ExamId, [QueryKeys.ExamName] = selected.ExamName });
        }

        return navigation.GoToAsync(Routes.Exams);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not sync the time zone ({ExceptionType})")]
    private partial void LogTimeZoneSyncFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the streak ({ExceptionType})")]
    private partial void LogStreakFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the last quiz ({ExceptionType})")]
    private partial void LogQuizzesFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the daily session ({ExceptionType})")]
    private partial void LogDailySessionFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not use the local copy of the daily session ({ExceptionType})")]
    private partial void LogDailySessionCopyFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the daily session quiz ({ExceptionType})")]
    private partial void LogDailySessionCreateFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the level ({ExceptionType})")]
    private partial void LogLevelFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not buy a streak freeze ({ExceptionType})")]
    private partial void LogBuyFreezeFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the API version ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);
}