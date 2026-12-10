using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Progress;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Diagnostics;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Settings screen: selected exam, daily goal, reminder, account and app version.</summary>
public sealed partial class SettingsViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IAuthService auth,
    IDialogService dialogs,
    ReminderService reminders,
    CrashReportingService crashReporting,
    ISelectedExamStore selectedExams,
    IOfflineQuizService offlineQuizzes,
    IQuestionNoteStore questionNotes,
    IAppInfoProvider appInfo,
    TimeProvider time,
    IScreenReaderAnnouncer announcer,
    ILogger<SettingsViewModel> logger) : ViewModelBase(announcer)
{
    public const string NoExamsText = "Todavía no hay oposiciones disponibles. Desliza hacia abajo para volver a cargar.";

    private const string ReminderDeniedNotice = "Activa las notificaciones de OpoStudy en los ajustes de Android para recibir el recordatorio.";

    /// <summary>Set while the switch is changed from code, so it does not trigger the toggle command.</summary>
    private bool _isSyncingReminder;

    /// <summary>Set while the reminder time is changed from code, so it does not trigger a save.</summary>
    private bool _suppressReminderTimeChange;

    /// <summary>Set while the exam picker is changed from code, so it does not save the selection.</summary>
    private bool _suppressExamChange;

    /// <summary>Token and number of the latest load, to tell a live load from a cancelled one still finishing.</summary>
    private CancellationToken _loadToken;

    private int _loadVersion;

    /// <summary>Account the displayed state was loaded for.</summary>
    private string? _loadedUserId;

    public ObservableCollection<ExamItem> Exams { get; } = [];

    [ObservableProperty]
    public partial ExamItem? SelectedExam { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDailyGoal), nameof(DailyGoalDescription), nameof(ShowInitialLoading), nameof(ShowRefreshIndicator))]
    public partial string DailyGoalText { get; set; } = string.Empty;

    public bool HasDailyGoal => DailyGoalText.Length > 0;

    /// <summary>What the screen reader says for the goal row; without a loaded goal it says only the label.</summary>
    public string DailyGoalDescription => HasDailyGoal ? $"Objetivo diario: {DailyGoalText}" : "Objetivo diario";

    /// <summary>Whether the reminder section is shown (only on platforms with a scheduler).</summary>
    public bool IsReminderSupported => reminders.IsSupported;

    [ObservableProperty]
    public partial bool ReminderEnabled { get; set; }

    /// <summary>Time of the reminder, as the time picker expects it.</summary>
    [ObservableProperty]
    public partial TimeSpan ReminderTime { get; set; } = ReminderSettings.DefaultTime.ToTimeSpan();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReminderNotice))]
    public partial string ReminderNotice { get; set; } = string.Empty;

    public bool HasReminderNotice => ReminderNotice.Length > 0;

    partial void OnReminderNoticeChanged(string value) => Announce(value);

    partial void OnHasNoExamsChanged(bool value)
    {
        if (value)
        {
            Announce(NoExamsText);
        }
    }

    /// <summary>False while the toggle command runs, so the switch cannot be flipped again meanwhile.</summary>
    [ObservableProperty]
    public partial bool IsReminderToggleEnabled { get; set; } = true;

    /// <summary>Whether crash reports are sent. Changing it saves the preference and applies it.</summary>
    [ObservableProperty]
    public partial bool CrashReportsEnabled { get; set; } = crashReporting.Enabled;

    partial void OnCrashReportsEnabledChanged(bool value) => crashReporting.SetEnabled(value);

    public string? Email => auth.Email;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMemberSince))]
    public partial string MemberSinceText { get; set; } = string.Empty;

    public bool HasMemberSince => MemberSinceText.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDesiredRetention), nameof(DesiredRetentionDescription))]
    public partial string DesiredRetentionText { get; set; } = string.Empty;

    public bool HasDesiredRetention => DesiredRetentionText.Length > 0;

    /// <summary>What the screen reader says for the retention row.</summary>
    public string DesiredRetentionDescription => HasDesiredRetention ? $"Retención objetivo: {DesiredRetentionText}" : "Retención objetivo";

    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");

    public string VersionText => $"Versión {appInfo.Version} ({appInfo.Build})";

    /// <summary>True while the exams, daily goal and profile are loading (separate from <c>IsBusy</c>, which guards sign-out and delete).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowInitialLoading), nameof(ShowRefreshIndicator))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsLoading { get; set; }

    /// <summary>True when the exams or the daily goal failed to load; shows the retry button.</summary>
    [ObservableProperty]
    public partial bool HasLoadError { get; set; }

    /// <summary>True when the exams loaded without error and the list is empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowExamPicker))]
    public partial bool HasNoExams { get; set; }

    /// <summary>The exam picker is hidden while the empty state is shown.</summary>
    public bool ShowExamPicker => !HasNoExams;

    /// <summary>Loading and nothing loaded yet (no exams and no daily goal).</summary>
    public bool ShowInitialLoading => IsLoading && Exams.Count == 0 && DailyGoalText.Length == 0;

    /// <summary>The pull-to-refresh spinner, only when there is data on screen: the first load shows its own indicator and text.</summary>
    public bool ShowRefreshIndicator => IsLoading && !ShowInitialLoading;

    public override async Task OnAppearingAsync()
    {
        // The page is cached by Shell: another account must not see the previous one's data while loading.
        if (auth.UserId != _loadedUserId)
        {
            ResetForNewUser();
        }

        _loadedUserId = auth.UserId;
        LoadReminder();
        OnPropertyChanged(nameof(Email));
        await LoadAllAsync(PageToken);
    }

    /// <summary>Drops everything loaded for the previous account, back to the first-load state.</summary>
    private void ResetForNewUser()
    {
        // A load still running for the previous account no longer counts as live: the next one starts anew.
        _loadVersion++;
        IsLoading = false;

        _suppressExamChange = true;
        try
        {
            Exams.Clear();
            SelectedExam = null;
        }
        finally
        {
            _suppressExamChange = false;
        }

        DailyGoalText = string.Empty;
        MemberSinceText = string.Empty;
        DesiredRetentionText = string.Empty;
        ReminderNotice = string.Empty;
        ErrorMessage = null;
        HasLoadError = false;
        HasNoExams = false;
    }

    /// <summary>No refresh while another load runs (RefreshView also runs the command when IsRefreshing turns true) or while signing out or deleting.</summary>
    private bool CanRefresh => IsNotBusy && !IsLoading;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, PageToken);
        await LoadAllAsync(linked.Token);
    }

    private async Task LoadAllAsync(CancellationToken cancellationToken)
    {
        if (IsLoading && !_loadToken.IsCancellationRequested)
        {
            // A live load is already running (appearing again, or a refresh): it brings the same data.
            // A cancelled one (the page went away and came back) does not, so a new load starts.
            return;
        }

        var version = ++_loadVersion;
        _loadToken = cancellationToken;
        ErrorMessage = null;
        HasLoadError = false;
        HasNoExams = false;
        IsLoading = true;
        try
        {
            // Independent loads: one failing must not hide what the others brought.
            await Task.WhenAll(
                LoadExamsAsync(cancellationToken),
                LoadDailyGoalAsync(cancellationToken),
                LoadProfileAsync(cancellationToken));
            HasNoExams = !HasLoadError && Exams.Count == 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page went away: nothing to show. A command must not rethrow it (it would crash the app).
        }
        finally
        {
            // A cancelled load that ends after a newer one started must not hide the newer one's indicator.
            if (version == _loadVersion)
            {
                IsLoading = false;
            }
        }
    }

    protected override void OnBusyChanged()
    {
        RefreshCommand.NotifyCanExecuteChanged();
        ChangeDailyGoalCommand.NotifyCanExecuteChanged();
        ChangeDesiredRetentionCommand.NotifyCanExecuteChanged();
        SignOutCommand.NotifyCanExecuteChanged();
        DeleteAccountCommand.NotifyCanExecuteChanged();
    }

    private async Task LoadExamsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var exams = await api.GetExamsAsync(cancellationToken);
            var saved = auth.UserId is { } userId ? selectedExams.Find(userId) : null;

            _suppressExamChange = true;
            try
            {
                Exams.Clear();
                foreach (var exam in exams)
                {
                    Exams.Add(new ExamItem(exam));
                }

                SelectedExam = Exams.FirstOrDefault(e => saved is not null && e.Exam.Id == saved.ExamId);
                OnPropertyChanged(nameof(ShowInitialLoading));
                OnPropertyChanged(nameof(ShowRefreshIndicator));
            }
            finally
            {
                _suppressExamChange = false;
            }

            if (saved is not null && SelectedExam is null)
            {
                // The saved exam no longer exists: forget it.
                selectedExams.Clear();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogExamsFailed(ex, ex.GetType().FullName);
            HasLoadError = true;
            ErrorMessage = ApiErrorMessages.From(ex);
        }
    }

    private async Task LoadDailyGoalAsync(CancellationToken cancellationToken)
    {
        try
        {
            var streak = await api.GetStreakAsync(cancellationToken);
            DailyGoalText = DailyGoalLabel(streak.DailyGoal);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogStreakFailed(ex, ex.GetType().FullName);
            HasLoadError = true;
            ErrorMessage = ApiErrorMessages.From(ex);
        }
    }

    /// <summary>Failures are only logged: the member-since line and the retention row stay hidden and the rest of the screen works.</summary>
    private async Task LoadProfileAsync(CancellationToken cancellationToken)
    {
        try
        {
            var me = await api.GetMeAsync(cancellationToken);
            var since = TimeZoneInfo.ConvertTime(me.CreatedAt, time.LocalTimeZone).ToString("d 'de' MMMM 'de' yyyy", SpanishCulture);
            MemberSinceText = $"Miembro desde {since}";
            DesiredRetentionText = DesiredRetentionChoices.Label(me.DesiredRetentionPercent);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogMemberSinceFailed(ex, ex.GetType().FullName);
        }
    }

    private static string DailyGoalLabel(int goal) =>
        string.Create(CultureInfo.InvariantCulture, $"{goal} preguntas al día");

    partial void OnSelectedExamChanged(ExamItem? value)
    {
        if (!_suppressExamChange && value is not null && auth.UserId is { } userId)
        {
            selectedExams.Save(userId, value.Exam.Id, value.Exam.Name);
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task ChangeDailyGoalAsync(CancellationToken cancellationToken)
    {
        var choice = await dialogs.ChooseAsync(
            "Objetivo diario",
            "Cancelar",
            [.. DailyGoalChoices.Values.Select(g => g.ToString(CultureInfo.InvariantCulture))]);
        if (choice is null || !int.TryParse(choice, CultureInfo.InvariantCulture, out var goal))
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var streak = await api.UpdateDailyGoalAsync(new UpdateDailyGoalRequest(goal), cancellationToken);
            reminders.UpdateFromStreak(streak);
            DailyGoalText = DailyGoalLabel(streak.DailyGoal);
        }
        catch (Exception ex)
        {
            LogGoalChangeFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task ChangeDesiredRetentionAsync(CancellationToken cancellationToken)
    {
        var choice = await dialogs.ChooseAsync(
            "Retención objetivo",
            "Cancelar",
            [.. DesiredRetentionChoices.Values.Select(DesiredRetentionChoices.OptionLabel)]);
        if (DesiredRetentionChoices.FromOptionLabel(choice) is not { } percent)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await api.UpdateDesiredRetentionAsync(new UpdateDesiredRetentionRequest(percent), cancellationToken);
            DesiredRetentionText = DesiredRetentionChoices.Label(percent);
        }
        catch (Exception ex)
        {
            LogRetentionChangeFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void LoadReminder()
    {
        var settings = reminders.Settings;
        SetReminderEnabled(settings.Enabled);
        _suppressReminderTimeChange = true;
        try
        {
            ReminderTime = settings.Time.ToTimeSpan();
        }
        finally
        {
            _suppressReminderTimeChange = false;
        }
    }

    partial void OnReminderEnabledChanged(bool value)
    {
        if (!_isSyncingReminder)
        {
            ToggleReminderCommand.Execute(null);
        }
    }

    partial void OnReminderTimeChanged(TimeSpan value)
    {
        if (!_suppressReminderTimeChange)
        {
            reminders.ChangeTime(TimeOnly.FromTimeSpan(value));
        }
    }

    private void SetReminderEnabled(bool value)
    {
        _isSyncingReminder = true;
        try
        {
            ReminderEnabled = value;
        }
        finally
        {
            _isSyncingReminder = false;
        }
    }

    [RelayCommand]
    private async Task ToggleReminderAsync()
    {
        ReminderNotice = string.Empty;
        IsReminderToggleEnabled = false;
        try
        {
            if (ReminderEnabled)
            {
                if (!await reminders.EnableAsync(reminders.Settings.Time))
                {
                    ReminderNotice = ReminderDeniedNotice;
                }
            }
            else
            {
                reminders.Disable();
            }
        }
        finally
        {
            // The switch always shows the saved state.
            SetReminderEnabled(reminders.Settings.Enabled);
            IsReminderToggleEnabled = true;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task SignOutAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            try
            {
                await auth.SignOutAsync();
            }
            finally
            {
                // Even if sign-out fails, no reminder may stay scheduled with this account's data.
                reminders.OnSignedOut();
                selectedExams.Clear();
            }

            await navigation.GoToAsync(Routes.Root(Routes.Login));
        }
        catch (Exception ex)
        {
            LogSignOutFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task DeleteAccountAsync(CancellationToken cancellationToken)
    {
        var confirmed = await dialogs.ConfirmAsync(
            "¿Borrar tu cuenta?",
            "Se borrarán tu cuenta y todo tu progreso. No se puede deshacer.",
            "Borrar",
            "Cancelar");
        if (!confirmed)
        {
            return;
        }

        // The uid is read now: after deleting the Firebase account there is no session to read it from.
        var userId = auth.UserId;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            // API data first, while the ID token is still valid; then the Firebase account.
            await api.DeleteMeAsync(cancellationToken);
            await auth.DeleteFirebaseAccountAsync(cancellationToken);
            await DeleteLocalDataAsync(userId);
            reminders.OnSignedOut();
            selectedExams.Clear();
            await navigation.GoToAsync(Routes.Root(Routes.Login));
        }
        catch (FirebaseAuthException ex) when (ex.Code == "CREDENTIAL_TOO_OLD_LOGIN_AGAIN")
        {
            await DeleteLocalDataAsync(userId);
            reminders.OnSignedOut();
            selectedExams.Clear();
            // The API data is already gone and the session was closed: go back to login and explain.
            await navigation.GoToAsync(Routes.Root(Routes.Login));
            await dialogs.AlertAsync("Borrar cuenta", AuthErrorMessages.From(ex.Code));
        }
        catch (Exception ex)
        {
            LogDeleteFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Deletes the offline queue and the notes of the deleted account. A failure is only logged: the account is already gone.</summary>
    private async Task DeleteLocalDataAsync(string? userId)
    {
        if (userId is null)
        {
            return;
        }

        try
        {
            await offlineQuizzes.DeleteUserDataAsync(userId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLocalDataFailed(ex, ex.GetType().FullName);
        }

        try
        {
            await questionNotes.DeleteUserDataAsync(userId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLocalDataFailed(ex, ex.GetType().FullName);
        }
    }

    [RelayCommand]
    private Task OpenStyleGuideAsync() => navigation.GoToAsync(Routes.StyleGuide);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the exams ({ExceptionType})")]
    private partial void LogExamsFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the profile ({ExceptionType})")]
    private partial void LogMemberSinceFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the daily goal ({ExceptionType})")]
    private partial void LogStreakFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not change the desired retention ({ExceptionType})")]
    private partial void LogRetentionChangeFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not change the daily goal ({ExceptionType})")]
    private partial void LogGoalChangeFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not sign out ({ExceptionType})")]
    private partial void LogSignOutFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not delete the account ({ExceptionType})")]
    private partial void LogDeleteFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not delete the local data ({ExceptionType})")]
    private partial void LogLocalDataFailed(Exception exception, string? exceptionType);
}