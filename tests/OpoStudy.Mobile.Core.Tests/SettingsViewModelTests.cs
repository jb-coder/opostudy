using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Users;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Diagnostics;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class SettingsViewModelTests
{
    private static readonly ExamResponse ExamA = new(Guid.NewGuid(), "a", "Programador C1", "Diputación", "C1");

    private static readonly ExamResponse ExamB = new(Guid.NewGuid(), "b", "Auxiliar C2", "Diputación", "C2");

    private static readonly string[] ExpectedGoalChoices = ["10", "20", "30", "50"];
    private static readonly string[] ExpectedRetentionChoices = ["80 %", "85 %", "90 % (recomendada)", "95 %"];

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly ISelectedExamStore _selectedExams = Substitute.For<ISelectedExamStore>();

    private readonly IAppInfoProvider _appInfo = Substitute.For<IAppInfoProvider>();

    private readonly OfflineDoubles _offline = new();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly FakeReminderStore _reminderStore = new();

    private readonly IReminderScheduler _scheduler = ReminderTestSupport.SupportedScheduler();

    private readonly FakeTimeProvider _time = new();

    private readonly ICrashReporter _crashReporter = Substitute.For<ICrashReporter>();

    private readonly FakePreferencesStore _preferences = new();

    public SettingsViewModelTests()
    {
        _auth.UserId.Returns("u1");
        _auth.Email.Returns("a@b.com");
        _appInfo.Version.Returns("1.2.3");
        _appInfo.Build.Returns("45");
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns([ExamA, ExamB]);
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith(10));
        _api.GetMeAsync(Arg.Any<CancellationToken>())
            .Returns(new UserProfileResponse(Guid.NewGuid(), new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero), null, 10, "Europe/Madrid", 90));
    }

    private static StreakResponse StreakWith(int goal) =>
        new(goal, new DateOnly(2026, 11, 20), 7, false, 5, 12, [], 1, 2, 200, 0);

    private readonly IQuestionNoteStore _noteStore = Substitute.For<IQuestionNoteStore>();

    private SettingsViewModel CreateSut() =>
        new(
            _api,
            _navigation,
            _auth,
            _dialogs,
            ReminderTestSupport.CreateService(_reminderStore, _scheduler, _time),
            new CrashReportingService(_crashReporter, new PreferencesCrashReportSettings(_preferences)),
            _selectedExams,
            _offline.Quizzes,
            _noteStore,
            _appInfo,
            _time,
            _announcer,
            NullLogger<SettingsViewModel>.Instance);

    [Fact]
    public async Task OnAppearingAsync_SavedExamInList_MarksItWithoutSaving()
    {
        _selectedExams.Find("u1").Returns(new SelectedExam(ExamB.Id, ExamB.Name));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Exams.Count.ShouldBe(2);
        sut.SelectedExam.ShouldNotBeNull().Exam.Id.ShouldBe(ExamB.Id);
        _selectedExams.DidNotReceiveWithAnyArgs().Save(default!, default, default!);
        sut.DailyGoalText.ShouldBe("10 preguntas al día");
    }

    [Fact]
    public async Task OnAppearingAsync_SavedExamNoLongerExists_ForgetsIt()
    {
        _selectedExams.Find("u1").Returns(new SelectedExam(Guid.NewGuid(), "Gone"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.SelectedExam.ShouldBeNull();
        _selectedExams.Received(1).Clear();
    }

    [Fact]
    public async Task SelectedExam_ChosenByUser_SavesIt()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.SelectedExam = sut.Exams[1];

        _selectedExams.Received(1).Save("u1", ExamB.Id, ExamB.Name);
    }

    [Fact]
    public async Task ChangeDailyGoalCommand_ChoiceMade_UpdatesGoalWithTheApi()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("20");
        _api.UpdateDailyGoalAsync(Arg.Is<UpdateDailyGoalRequest>(r => r.DailyGoal == 20), Arg.Any<CancellationToken>())
            .Returns(StreakWith(20));
        var sut = CreateSut();

        await sut.ChangeDailyGoalCommand.ExecuteAsync(null);

        sut.DailyGoalText.ShouldBe("20 preguntas al día");
        await _dialogs.Received(1).ChooseAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Is<IReadOnlyList<string>>(o => o.SequenceEqual(ExpectedGoalChoices)));
    }

    [Fact]
    public async Task ChangeDailyGoalCommand_ChoiceMade_UpdatesTheReminderSnapshotWithTheReturnedStreak()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("30");
        _api.UpdateDailyGoalAsync(Arg.Any<UpdateDailyGoalRequest>(), Arg.Any<CancellationToken>()).Returns(StreakWith(30));
        var sut = CreateSut();

        await sut.ChangeDailyGoalCommand.ExecuteAsync(null);

        var snapshot = _reminderStore.Snapshot.ShouldNotBeNull();
        snapshot.DailyGoal.ShouldBe(30);
        snapshot.AnsweredToday.ShouldBe(7);
    }

    [Fact]
    public async Task ChangeDailyGoalCommand_Dismissed_DoesNotCallApi()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns((string?)null);
        var sut = CreateSut();

        await sut.ChangeDailyGoalCommand.ExecuteAsync(null);

        await _api.DidNotReceive().UpdateDailyGoalAsync(Arg.Any<UpdateDailyGoalRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeDailyGoalCommand_ApiFails_ShowsError()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("30");
        _api.UpdateDailyGoalAsync(Arg.Any<UpdateDailyGoalRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.ChangeDailyGoalCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_ProfileLoaded_ShowsDesiredRetention()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasDesiredRetention.ShouldBeTrue();
        sut.DesiredRetentionText.ShouldBe("90 %");
        sut.DesiredRetentionDescription.ShouldBe("Retención objetivo: 90 %");
    }

    [Fact]
    public async Task OnAppearingAsync_ProfileFails_HidesDesiredRetention()
    {
        _api.GetMeAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasDesiredRetention.ShouldBeFalse();
        sut.DesiredRetentionDescription.ShouldBe("Retención objetivo");
    }

    [Fact]
    public async Task ChangeDesiredRetentionCommand_ChoiceMade_UpdatesWithTheApiAndShowsIt()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("95 %");
        var sut = CreateSut();

        await sut.ChangeDesiredRetentionCommand.ExecuteAsync(null);

        await _api.Received(1).UpdateDesiredRetentionAsync(Arg.Is<UpdateDesiredRetentionRequest>(r => r.DesiredRetentionPercent == 95), Arg.Any<CancellationToken>());
        sut.DesiredRetentionText.ShouldBe("95 %");
        await _dialogs.Received(1).ChooseAsync(
            "Retención objetivo",
            "Cancelar",
            Arg.Is<IReadOnlyList<string>>(o => o.SequenceEqual(ExpectedRetentionChoices)));
    }

    [Fact]
    public async Task ChangeDesiredRetentionCommand_RecommendedOption_SendsNinety()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("90 % (recomendada)");
        var sut = CreateSut();

        await sut.ChangeDesiredRetentionCommand.ExecuteAsync(null);

        await _api.Received(1).UpdateDesiredRetentionAsync(Arg.Is<UpdateDesiredRetentionRequest>(r => r.DesiredRetentionPercent == 90), Arg.Any<CancellationToken>());
        sut.DesiredRetentionText.ShouldBe("90 %");
    }

    [Fact]
    public async Task ChangeDesiredRetentionCommand_Dismissed_DoesNotCallApi()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns((string?)null);
        var sut = CreateSut();

        await sut.ChangeDesiredRetentionCommand.ExecuteAsync(null);

        await _api.DidNotReceive().UpdateDesiredRetentionAsync(Arg.Any<UpdateDesiredRetentionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeDesiredRetentionCommand_ApiFails_ShowsErrorAndKeepsTheText()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("85 %");
        _api.UpdateDesiredRetentionAsync(Arg.Any<UpdateDesiredRetentionRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.ChangeDesiredRetentionCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
        sut.DesiredRetentionText.ShouldBe("90 %");
    }

    [Fact]
    public async Task OnAppearingAsync_ReminderSaved_ShowsSettings()
    {
        _reminderStore.Settings = new ReminderSettings(true, new TimeOnly(21, 15));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsReminderSupported.ShouldBeTrue();
        sut.ReminderEnabled.ShouldBeTrue();
        sut.ReminderTime.ShouldBe(new TimeSpan(21, 15, 0));
        await _scheduler.DidNotReceive().RequestPermissionAsync();
    }

    [Fact]
    public async Task ReminderTime_FreeTimeChosen_ReachesTheService()
    {
        _reminderStore.Settings = new ReminderSettings(true, ReminderSettings.DefaultTime);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderTime = new TimeSpan(7, 45, 0);

        _reminderStore.Settings.Time.ShouldBe(new TimeOnly(7, 45));
        _scheduler.Received().Schedule(Arg.Any<DateTimeOffset>());
    }

    [Fact]
    public async Task ReminderTime_ReminderDisabled_OnlySavesTheTime()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderTime = new TimeSpan(7, 45, 0);

        _reminderStore.Settings.ShouldBe(new ReminderSettings(false, new TimeOnly(7, 45)));
        _scheduler.DidNotReceive().Schedule(Arg.Any<DateTimeOffset>());
    }

    [Fact]
    public async Task OnAppearingAsync_ReminderTimeLoaded_DoesNotSaveIt()
    {
        _reminderStore.Settings = new ReminderSettings(true, new TimeOnly(21, 0));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _scheduler.DidNotReceive().Schedule(Arg.Any<DateTimeOffset>());
    }

    [Fact]
    public void CrashReportsEnabled_NothingSaved_IsTrue() => CreateSut().CrashReportsEnabled.ShouldBeTrue();

    [Fact]
    public void CrashReportsEnabled_SavedAsFalse_IsFalse()
    {
        _preferences.Values[PreferencesCrashReportSettings.EnabledKey] = "false";

        CreateSut().CrashReportsEnabled.ShouldBeFalse();
    }

    [Fact]
    public void CrashReportsEnabled_Disabled_SavesAndApplies()
    {
        var sut = CreateSut();

        sut.CrashReportsEnabled = false;

        _preferences.Values[PreferencesCrashReportSettings.EnabledKey].ShouldBe("false");
        _crashReporter.Received(1).SetCollectionEnabled(false);
    }

    [Fact]
    public void CrashReportsEnabled_ReEnabled_SavesAndApplies()
    {
        _preferences.Values[PreferencesCrashReportSettings.EnabledKey] = "false";
        var sut = CreateSut();

        sut.CrashReportsEnabled = true;

        _preferences.Values[PreferencesCrashReportSettings.EnabledKey].ShouldBe("true");
        _crashReporter.Received(1).SetCollectionEnabled(true);
    }

    [Fact]
    public async Task ReminderEnabled_SwitchedOnWithPermission_EnablesAndSchedules()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderEnabled = true;

        _reminderStore.Settings.Enabled.ShouldBeTrue();
        _scheduler.Received().Schedule(Arg.Any<DateTimeOffset>());
        sut.HasReminderNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task ReminderEnabled_SwitchedOnWithPermissionDenied_TurnsBackOffAndExplains()
    {
        _scheduler.RequestPermissionAsync().Returns(false);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderEnabled = true;

        sut.ReminderEnabled.ShouldBeFalse();
        _reminderStore.Settings.Enabled.ShouldBeFalse();
        sut.ReminderNotice.ShouldBe("Activa las notificaciones de OpoStudy en los ajustes de Android para recibir el recordatorio.");
        sut.HasReminderNotice.ShouldBeTrue();
    }

    [Fact]
    public async Task ChangeDailyGoalCommand_ApiFails_AnnouncesTheErrorOnce()
    {
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("30");
        _api.UpdateDailyGoalAsync(Arg.Any<UpdateDailyGoalRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.ChangeDailyGoalCommand.ExecuteAsync(null);

        _announcer.Received(1).Announce(sut.ErrorMessage!);
    }

    [Fact]
    public async Task ReminderEnabled_SwitchedOnWithPermissionDenied_AnnouncesTheNoticeOnce()
    {
        _scheduler.RequestPermissionAsync().Returns(false);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderEnabled = true;

        _announcer.Received(1).Announce(sut.ReminderNotice);
    }

    [Fact]
    public async Task OnAppearingAsync_ExamsFail_AnnouncesTheLoadErrorOnce()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _announcer.Received(1).Announce(sut.ErrorMessage!);
    }

    [Fact]
    public async Task OnAppearingAsync_NoExams_AnnouncesTheEmptyStateOnce()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns([]);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _announcer.Received(1).Announce(SettingsViewModel.NoExamsText);
    }

    [Fact]
    public async Task OnAppearingAsync_Success_AnnouncesNothing()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _announcer.DidNotReceiveWithAnyArgs().Announce(default!);
    }

    [Fact]
    public async Task ReminderEnabled_SwitchedOff_DisablesAndCancels()
    {
        _reminderStore.Settings = new ReminderSettings(true, ReminderSettings.DefaultTime);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderEnabled = false;

        _reminderStore.Settings.Enabled.ShouldBeFalse();
        _scheduler.Received().Cancel();
    }

    [Fact]
    public async Task ToggleReminderCommand_PermissionPending_DisablesSwitchUntilDone()
    {
        var permission = new TaskCompletionSource<bool>();
        _scheduler.RequestPermissionAsync().Returns(permission.Task);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ReminderEnabled = true;

        sut.IsReminderToggleEnabled.ShouldBeFalse();
        permission.SetResult(true);
        await sut.ToggleReminderCommand.ExecutionTask.ShouldNotBeNull();
        sut.IsReminderToggleEnabled.ShouldBeTrue();
        sut.ReminderEnabled.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_ShowsLocalDataAndError()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _reminderStore.Settings = new ReminderSettings(true, new TimeOnly(19, 30));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasError.ShouldBeTrue();
        sut.Exams.ShouldBeEmpty();
        sut.Email.ShouldBe("a@b.com");
        sut.ReminderTime.ShouldBe(new TimeSpan(19, 30, 0));
        sut.VersionText.ShouldBe("Versión 1.2.3 (45)");
    }

    [Fact]
    public void VersionText_AppInfo_ShowsVersionAndBuild() =>
        CreateSut().VersionText.ShouldBe("Versión 1.2.3 (45)");

    [Fact]
    public async Task OpenStyleGuideCommand_Executed_NavigatesToStyleGuide()
    {
        await CreateSut().OpenStyleGuideCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.StyleGuide);
    }

    [Fact]
    public async Task SignOutCommand_Executed_CancelsReminderClearsSnapshotAndForgetsExam()
    {
        _reminderStore.Snapshot = new ReminderSnapshot(new DateOnly(2026, 11, 20), 3, 10, false, 2);
        var sut = CreateSut();

        await sut.SignOutCommand.ExecuteAsync(null);

        _scheduler.Received(1).Cancel();
        _reminderStore.Snapshot.ShouldBeNull();
        _selectedExams.Received(1).Clear();
    }

    [Fact]
    public async Task SignOutCommand_SignOutFails_StillCancelsReminderAndForgetsExam()
    {
        _auth.SignOutAsync().ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.SignOutCommand.ExecuteAsync(null);

        _scheduler.Received(1).Cancel();
        _reminderStore.Snapshot.ShouldBeNull();
        _selectedExams.Received(1).Clear();
    }

    [Fact]
    public async Task SignOutCommand_WhileBusy_CannotExecute()
    {
        var gate = new TaskCompletionSource();
        _auth.SignOutAsync().Returns(gate.Task);
        var sut = CreateSut();

        var running = sut.SignOutCommand.ExecuteAsync(null);

        sut.SignOutCommand.CanExecute(null).ShouldBeFalse();

        gate.SetResult();
        await running;

        sut.SignOutCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task SignOutCommand_NavigationFails_ShowsErrorAndResetsBusy()
    {
        _navigation.GoToAsync(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object>?>())
            .ThrowsAsync(new InvalidOperationException());
        var sut = CreateSut();

        await sut.SignOutCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task SignOutCommand_Executed_SignsOutAndNavigatesToLogin()
    {
        await CreateSut().SignOutCommand.ExecuteAsync(null);

        await _auth.Received(1).SignOutAsync();
        await _navigation.Received(1).GoToAsync("//login");
    }

    [Fact]
    public async Task DeleteAccountCommand_Cancelled_CallsNothing()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await CreateSut().DeleteAccountCommand.ExecuteAsync(null);

        await _api.DidNotReceiveWithAnyArgs().DeleteMeAsync(TestContext.Current.CancellationToken);
        await _auth.DidNotReceiveWithAnyArgs().DeleteFirebaseAccountAsync(TestContext.Current.CancellationToken);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
        _selectedExams.DidNotReceive().Clear();
    }

    [Fact]
    public async Task DeleteAccountCommand_Confirmed_DeletesApiThenFirebaseThenNavigatesAndForgetsExam()
    {
        _dialogs.ConfirmAsync("¿Borrar tu cuenta?", "Se borrarán tu cuenta y todo tu progreso. No se puede deshacer.", "Borrar", "Cancelar").Returns(true);

        await CreateSut().DeleteAccountCommand.ExecuteAsync(null);

        Received.InOrder(() =>
        {
            _api.DeleteMeAsync(Arg.Any<CancellationToken>());
            _auth.DeleteFirebaseAccountAsync(Arg.Any<CancellationToken>());
            _navigation.GoToAsync("//login");
        });
        _selectedExams.Received(1).Clear();
    }

    [Fact]
    public async Task DeleteAccountCommand_ApiFails_DoesNotTouchFirebase()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.DeleteMeAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.DeleteAccountCommand.ExecuteAsync(null);

        await _auth.DidNotReceiveWithAnyArgs().DeleteFirebaseAccountAsync(TestContext.Current.CancellationToken);
        sut.ErrorMessage.ShouldBe(ApiErrorMessages.Unreachable);
        sut.IsBusy.ShouldBeFalse();
        _selectedExams.DidNotReceive().Clear();
    }

    [Fact]
    public async Task DeleteAccountCommand_CredentialTooOld_NavigatesToLoginAlertsAndForgetsExam()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _auth.DeleteFirebaseAccountAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new FirebaseAuthException("CREDENTIAL_TOO_OLD_LOGIN_AGAIN"));

        await CreateSut().DeleteAccountCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync("//login");
        await _dialogs.Received(1).AlertAsync(Arg.Any<string>(), AuthErrorMessages.CredentialTooOld);
        _selectedExams.Received(1).Clear();
    }

    [Fact]
    public async Task DeleteAccountCommand_Success_DeletesTheLocalDataOfTheUserReadBeforehand()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _auth.UserId.Returns("uid-1");
        _auth.DeleteFirebaseAccountAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _auth.UserId.Returns((string?)null);
            return Task.CompletedTask;
        });

        await CreateSut().DeleteAccountCommand.ExecuteAsync(null);

        await _offline.Quizzes.Received(1).DeleteUserDataAsync("uid-1", Arg.Any<CancellationToken>());
        await _noteStore.Received(1).DeleteUserDataAsync("uid-1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAccountCommand_ApiFailsAfterConfirming_KeepsTheLocalData()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.DeleteMeAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());

        await CreateSut().DeleteAccountCommand.ExecuteAsync(null);

        await _offline.Quizzes.DidNotReceiveWithAnyArgs().DeleteUserDataAsync(default!, TestContext.Current.CancellationToken);
        await _noteStore.DidNotReceiveWithAnyArgs().DeleteUserDataAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task OnAppearingAsync_ProfileLoaded_ShowsMemberSince()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MemberSinceText.ShouldBe("Miembro desde 5 de marzo de 2026");
        sut.HasMemberSince.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_CreatedNearMidnightUtc_UsesLocalDate()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test"));
        _api.GetMeAsync(Arg.Any<CancellationToken>())
            .Returns(new UserProfileResponse(Guid.NewGuid(), new DateTimeOffset(2026, 3, 5, 23, 30, 0, TimeSpan.Zero), null, 10, "Europe/Madrid", 90));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MemberSinceText.ShouldBe("Miembro desde 6 de marzo de 2026");
    }

    [Fact]
    public async Task OnAppearingAsync_ProfileFails_HidesMemberSinceWithoutError()
    {
        _api.GetMeAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasMemberSince.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_Executed_ReloadsExamsAndGoal()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith(30));

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.DailyGoalText.ShouldBe("30 preguntas al día");
        await _api.Received(2).GetExamsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowInitialLoading_WhileLoading_IsTrueAndFalseAfter()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        var goalGate = new TaskCompletionSource<StreakResponse>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(goalGate.Task);
        var sut = CreateSut();

        var load = sut.OnAppearingAsync();

        sut.IsLoading.ShouldBeTrue();
        sut.ShowInitialLoading.ShouldBeTrue();
        gate.SetResult([ExamA]);
        goalGate.SetResult(StreakWith(10));
        await load;
        sut.IsLoading.ShouldBeFalse();
        sut.ShowInitialLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task ShowInitialLoading_ExamsArriveFirst_TurnsFalseAndNotifies()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        var goalGate = new TaskCompletionSource<StreakResponse>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(goalGate.Task);
        var sut = CreateSut();
        var changed = new List<string?>();
        var load = sut.OnAppearingAsync();
        sut.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        gate.SetResult([ExamA]);

        sut.ShowInitialLoading.ShouldBeFalse();
        changed.ShouldContain(nameof(SettingsViewModel.ShowInitialLoading));
        goalGate.SetResult(StreakWith(10));
        await load;
    }

    [Fact]
    public void ShowRefreshIndicator_FirstLoad_IsFalse()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(new TaskCompletionSource<StreakResponse>().Task);
        var sut = CreateSut();

        _ = sut.OnAppearingAsync();

        sut.ShowInitialLoading.ShouldBeTrue();
        sut.ShowRefreshIndicator.ShouldBeFalse();
        gate.SetResult([ExamA]);
        sut.ShowRefreshIndicator.ShouldBeTrue();
    }

    [Fact]
    public async Task ShowRefreshIndicator_RefreshWithData_IsTrueWhileLoading()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        var gate = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);

        var refresh = sut.RefreshCommand.ExecuteAsync(null);

        sut.ShowRefreshIndicator.ShouldBeTrue();
        gate.SetResult([ExamA]);
        await refresh;
        sut.ShowRefreshIndicator.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_WhileLoading_CannotExecuteAndDoesNotReload()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith(10));
        var sut = CreateSut();

        var load = sut.OnAppearingAsync();

        sut.RefreshCommand.CanExecute(null).ShouldBeFalse();
        await sut.OnAppearingAsync();
        sut.IsLoading.ShouldBeTrue();
        gate.SetResult([ExamA]);
        await load;
        sut.IsLoading.ShouldBeFalse();
        sut.RefreshCommand.CanExecute(null).ShouldBeTrue();
        await _api.Received(1).GetExamsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnAppearingAsync_ReappearsBeforeCancelledLoadEnds_LoadsAgain()
    {
        // The first request ignores the token, so the cancelled load is still running when the page comes back.
        var first = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        var second = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(first.Task, second.Task);
        var sut = CreateSut();

        var stale = sut.OnAppearingAsync();
        sut.OnDisappearing();
        var load = sut.OnAppearingAsync();
        first.SetException(new TaskCanceledException());
        await stale;

        sut.IsLoading.ShouldBeTrue();
        second.SetResult([ExamA, ExamB]);
        await load;
        sut.IsLoading.ShouldBeFalse();
        sut.Exams.Count.ShouldBe(2);
        sut.HasError.ShouldBeFalse();
        await _api.Received(2).GetExamsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshCommand_WhileSigningOut_CannotExecute()
    {
        var gate = new TaskCompletionSource();
        _auth.SignOutAsync().Returns(gate.Task);
        var sut = CreateSut();

        var running = sut.SignOutCommand.ExecuteAsync(null);

        sut.RefreshCommand.CanExecute(null).ShouldBeFalse();
        gate.SetResult();
        await running;
    }

    [Fact]
    public async Task DailyGoalDescription_GoalNotLoaded_SaysOnlyTheLabel()
    {
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasDailyGoal.ShouldBeFalse();
        sut.DailyGoalDescription.ShouldBe("Objetivo diario");
    }

    [Fact]
    public async Task DailyGoalDescription_GoalLoaded_IncludesTheGoal()
    {
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith(20));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasDailyGoal.ShouldBeTrue();
        sut.DailyGoalDescription.ShouldBe("Objetivo diario: 20 preguntas al día");
    }

    [Fact]
    public async Task HasLoadError_ExamsFail_IsTrue()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasLoadError.ShouldBeTrue();
        sut.HasError.ShouldBeTrue();
    }

    [Fact]
    public async Task HasLoadError_GoalFails_IsTrue()
    {
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasLoadError.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshCommand_HttpTimeout_ShowsLoadErrorWithoutThrowing()
    {
        // HttpClient reports its timeout as a TaskCanceledException although nobody cancelled the command.
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new TaskCanceledException());
        var sut = CreateSut();

        await Should.NotThrowAsync(() => sut.RefreshCommand.ExecuteAsync(null));

        sut.HasLoadError.ShouldBeTrue();
        sut.ErrorMessage.ShouldBe(ApiErrorMessages.Timeout);
        sut.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_Cancelled_DoesNotThrowNorShowError()
    {
        var sut = CreateSut();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return (IReadOnlyList<ExamResponse>)[];
        });

        var refresh = sut.RefreshCommand.ExecuteAsync(null);
        sut.RefreshCommand.Cancel();

        await Should.NotThrowAsync(() => refresh);
        sut.HasLoadError.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
        sut.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task HasLoadError_Success_IsFalse()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasLoadError.ShouldBeFalse();
    }

    [Fact]
    public async Task HasLoadError_RetrySucceeds_IsClearedWithTheMessage()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns([ExamA]);

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasLoadError.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task HasNoExams_EmptyList_IsTrue()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns([]);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasNoExams.ShouldBeTrue();
    }

    [Fact]
    public async Task HasNoExams_WithExams_IsFalse()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasNoExams.ShouldBeFalse();
    }

    [Fact]
    public async Task HasNoExams_LoadFails_IsFalse()
    {
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasNoExams.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_OtherUserSignedIn_ClearsPreviousUserData()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.Exams.Count.ShouldBe(2);
        sut.DailyGoalText.ShouldNotBeEmpty();
        sut.MemberSinceText.ShouldNotBeEmpty();

        _auth.UserId.Returns("u2");
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _api.GetMeAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        await sut.OnAppearingAsync();

        sut.Exams.ShouldBeEmpty();
        sut.SelectedExam.ShouldBeNull();
        sut.DailyGoalText.ShouldBeEmpty();
        sut.MemberSinceText.ShouldBeEmpty();
    }

    [Fact]
    public async Task OnAppearingAsync_OtherUserSignedInWhileLoadPending_StartsNewLoad()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(pending.Task);
        var sut = CreateSut();
        var first = sut.OnAppearingAsync();

        _auth.UserId.Returns("u2");
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns([ExamB]);
        await sut.OnAppearingAsync();

        sut.Exams.Single().Exam.Id.ShouldBe(ExamB.Id);
        pending.SetResult([ExamA]);
        await first;
    }

    [Fact]
    public async Task OnAppearingAsync_SameUserAppearsAgain_KeepsDataWhileReloading()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        var pending = new TaskCompletionSource<IReadOnlyList<ExamResponse>>();
        _api.GetExamsAsync(Arg.Any<CancellationToken>()).Returns(pending.Task);

        var reload = sut.OnAppearingAsync();

        sut.Exams.Count.ShouldBe(2);
        sut.DailyGoalText.ShouldBe("10 preguntas al día");
        pending.SetResult([ExamA, ExamB]);
        await reload;
    }
}
