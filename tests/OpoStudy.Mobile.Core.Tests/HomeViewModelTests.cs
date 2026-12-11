using System.Net;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Reviews;
using OpoStudy.Contracts.SystemInfo;
using OpoStudy.Contracts.Users;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Widgets;
using OpoStudy.Mobile.Core.Updates;
using OpoStudy.Mobile.Core.ViewModels;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class HomeViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    public HomeViewModelTests()
    {
        _api.GetMeAsync(Arg.Any<CancellationToken>())
            .Returns(new UserProfileResponse(Guid.NewGuid(), new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero), null, 10, "Europe/Madrid", 90));
        _auth.Email.Returns("a@b.com");
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith());
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).Returns(new LevelResponse(4, 1030, 230, 400, 120, 1030));
    }

    private static StreakResponse StreakWith(int goal = 10, int answered = 7, bool met = false, int current = 5, int longest = 12) =>
        new(goal, new DateOnly(2026, 11, 20), answered, met, current, longest, [], 1, 2, 200, 0);

    [Fact]
    public async Task RefreshCommand_TimeZoneDiffers_UpdatesThenLoadsStreak()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Atlantic/Canary", TimeSpan.Zero, "x", "x"));
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        await _api.Received(1).UpdateTimeZoneAsync(Arg.Is<UpdateTimeZoneRequest>(r => r.TimeZone == "Atlantic/Canary"), Arg.Any<CancellationToken>());
        await _api.Received(1).GetStreakAsync(Arg.Any<CancellationToken>());
        sut.HasStreak.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshCommand_TimeZoneMatches_DoesNotUpdate()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Europe/Madrid", TimeSpan.FromHours(1), "x", "x"));
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        await _api.DidNotReceive().UpdateTimeZoneAsync(Arg.Any<UpdateTimeZoneRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshCommand_TimeZoneUpdateFails_StillLoadsStreakWithoutError()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Atlantic/Canary", TimeSpan.Zero, "x", "x"));
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.UpdateTimeZoneAsync(Arg.Any<UpdateTimeZoneRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeFalse();
        sut.HasStreak.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshCommand_StreakLoadFails_KeepsScreenWithoutError()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeFalse();
        sut.ApiVersion.ShouldBe("0.1.0");
        sut.HasStreak.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_AlreadyLoaded_ReloadsOnlyStreak()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OnAppearingAsync();

        await _api.Received(1).GetVersionAsync(Arg.Any<CancellationToken>());
        await _api.Received(1).GetMeAsync(Arg.Any<CancellationToken>());
        await _api.Received(2).GetStreakAsync(Arg.Any<CancellationToken>());
        await _api.Received(2).GetLevelAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshCommand_StreakLoaded_FillsCardTexts()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.GoalProgressText.ShouldBe("7 de 10 preguntas");
        sut.GoalProgress.ShouldBe(0.7);
        sut.StreakText.ShouldBe("5 días");
        sut.LongestStreakText.ShouldBe("Mejor racha: 12");
        sut.KeepStreakText.ShouldBe("Responde 3 preguntas más para mantener tu racha");
    }

    [Fact]
    public async Task StreakDescription_StreakLoaded_IsFullSentence()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.StreakDescription.ShouldBe("Racha de 5 días");
    }

    [Fact]
    public void StreakDescription_NotLoaded_IsEmpty() =>
        CreateSut().StreakDescription.ShouldBeEmpty();

    private async Task<HomeViewModel> LoadedSutAsync()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);
        return sut;
    }

    [Fact]
    public async Task RefreshCommand_StreakAndLevelLoaded_FillsFreezeTexts()
    {
        var sut = await LoadedSutAsync();

        sut.FreezesText.ShouldBe("Protectores: 1 de 2");
        sut.BuyFreezeText.ShouldBe("Comprar protector · 200 XP");
        sut.BuyStreakFreezeCommand.CanExecute(null).ShouldBeTrue();
        sut.HasSpendableXpText.ShouldBeFalse();
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_ConfirmationCancelled_DoesNotCallApi()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        await _api.DidNotReceive().BuyStreakFreezeAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_Confirmed_RefreshesStreakAndLevel()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), "¿Comprar un protector de racha por 200 XP? Se gastará solo si un día no cumples el objetivo.", Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.BuyStreakFreezeAsync(Arg.Any<CancellationToken>()).Returns(StreakWith() with { StreakFreezes = 2 });
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).Returns(new LevelResponse(4, 1030, 230, 400, 120, 830));

        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        sut.FreezesText.ShouldBe("Protectores: 2 de 2");
        sut.BuyFreezeText.ShouldBe("Tienes el máximo de protectores");
        sut.BuyStreakFreezeCommand.CanExecute(null).ShouldBeFalse();
        sut.SpendableXpText.ShouldBe("Disponible: 830 XP");
        sut.HasSpendableXpText.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_Rejected_ShowsProblemMessage()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.BuyStreakFreezeAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"Ya tienes el máximo de 2 protectores.","code":"streak.freezes_full"}"""));

        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        sut.BuyFreezeErrorMessage.ShouldBe("Ya tienes el máximo de 2 protectores.");
        sut.HasBuyFreezeError.ShouldBeTrue();
        sut.ErrorMessage.ShouldBeNull();
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_Rejected_AnnouncesTheMessageOnce()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.BuyStreakFreezeAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"Ya tienes el máximo de 2 protectores.","code":"streak.freezes_full"}"""));

        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        _announcer.Received(1).Announce("Ya tienes el máximo de 2 protectores.");
    }

    [Fact]
    public async Task RefreshCommand_LevelFails_AnnouncesTheLevelErrorOnce()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        _announcer.Received(1).Announce(sut.LevelErrorMessage!);
    }

    [Fact]
    public async Task RefreshCommand_ApiFails_AnnouncesTheLoadErrorOnce()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        _announcer.Received(1).Announce(sut.ErrorMessage!);
    }

    [Fact]
    public async Task RefreshCommand_Success_AnnouncesNothing()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        _announcer.DidNotReceiveWithAnyArgs().Announce(default!);
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_AfterRejection_SuccessfulPurchaseClearsError()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.BuyStreakFreezeAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<StreakResponse>(ProblemAsync("""{"title":"Error.","code":"xp.insufficient"}""").GetAwaiter().GetResult()),
                _ => Task.FromResult(StreakWith()));
        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);
        sut.HasBuyFreezeError.ShouldBeTrue();

        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        sut.BuyFreezeErrorMessage.ShouldBeNull();
        sut.HasBuyFreezeError.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_AfterFailedPurchase_ClearsPurchaseError()
    {
        var sut = await LoadedSutAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _api.BuyStreakFreezeAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"Error.","code":"xp.insufficient"}"""));
        await sut.BuyStreakFreezeCommand.ExecuteAsync(null);

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.BuyFreezeErrorMessage.ShouldBeNull();
    }

    [Fact]
    public async Task RefreshCommand_FreezesUsedNow_ShowsNotice()
    {
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(StreakWith() with { FreezesUsedNow = 2 });

        var sut = await LoadedSutAsync();

        sut.HasFreezesNotice.ShouldBeTrue();
        sut.FreezesNotice.ShouldBe("2 protectores han salvado tu racha");
    }

    [Fact]
    public async Task BuyStreakFreezeCommand_NotEnoughSpendableXp_CannotExecute()
    {
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).Returns(new LevelResponse(1, 150, 50, 100, 0, 150));

        var sut = await LoadedSutAsync();

        sut.BuyFreezeText.ShouldBe("Necesitas 200 XP disponibles");
        sut.BuyStreakFreezeCommand.CanExecute(null).ShouldBeFalse();
    }

    private static async Task<Refit.ApiException> ProblemAsync(string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/v1/me/streak-freezes");
        using var response = new HttpResponseMessage(System.Net.HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/problem+json"),
        };
        return await Refit.ApiException.Create(request, HttpMethod.Post, response, new Refit.RefitSettings());
    }

    [Fact]
    public async Task RefreshCommand_LevelLoaded_FillsCardTexts()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasLevel.ShouldBeTrue();
        sut.LevelTitleText.ShouldBe("Nivel 4");
        sut.LevelDetailText.ShouldBe("230 / 400 XP para el nivel 5");
        sut.XpTodayText.ShouldBe("Hoy: +120 XP");
        sut.LevelProgress.ShouldBe(0.575);
    }

    [Fact]
    public async Task RefreshCommand_LevelFails_ShowsErrorOnlyOnLevelCard()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasLevelError.ShouldBeTrue();
        sut.HasLevel.ShouldBeFalse();
        sut.HasStreak.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    private readonly FakeTimeProvider _time = new();

    private readonly FakeReminderStore _reminderStore = new();

    private readonly IReminderScheduler _scheduler = ReminderTestSupport.SupportedScheduler();

    private readonly ISelectedExamStore _selectedExams = Substitute.For<ISelectedExamStore>();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly IAppUpdateService _updates = Substitute.For<IAppUpdateService>();

    private readonly IExternalLinkOpener _linkOpener = Substitute.For<IExternalLinkOpener>();

    private readonly IStudyWidgetUpdater _widgetUpdater = Substitute.For<IStudyWidgetUpdater>();

    private readonly FakePreferencesStore _preferences = new();

    private StudyWidgetService _widget => ReminderTestSupport.CreateWidget(_reminderStore, _preferences, _widgetUpdater, _time);

    private LaunchActionQueue _launchActions { get; } = new(TimeProvider.System);

    private HomeViewModel CreateSut() =>
        new(_api, _navigation, _auth, _selectedExams, _dialogs, _time, new ReminderService(_reminderStore, _scheduler, _time, _widget), _widget, _launchActions, _offline.Quizzes, _offline.Synchronizer, _offline.State, _announcer, _updates, _linkOpener, NullLogger<HomeViewModel>.Instance);

    [Fact]
    public async Task OnAppearingAsync_UpdateRecommended_ShowsNoticeWithLatestVersion()
    {
        _updates.ShouldShowUpdateNotice.Returns(true);
        _updates.LatestVersion.Returns("0.9.0");
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowUpdateNotice.ShouldBeTrue();
        sut.UpdateNoticeText.ShouldBe("Hay una versión nueva de OpoStudy (0.9.0).");
    }

    [Fact]
    public async Task OnAppearingAsync_NoUpdate_HidesNotice()
    {
        _updates.ShouldShowUpdateNotice.Returns(false);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowUpdateNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task DismissUpdateNoticeCommand_Executed_HidesNoticeAndRemembersIt()
    {
        _updates.ShouldShowUpdateNotice.Returns(true);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.DismissUpdateNoticeCommand.Execute(null);

        sut.ShowUpdateNotice.ShouldBeFalse();
        _updates.Received(1).DismissUpdateNotice();
    }

    [Fact]
    public async Task DownloadUpdateCommand_Executed_OpensDownloadLink()
    {
        var url = new Uri("https://example.com/releases");
        _updates.DownloadUrl.Returns(url);
        var sut = CreateSut();

        await sut.DownloadUpdateCommand.ExecuteAsync(null);

        await _linkOpener.Received(1).OpenAsync(url);
    }

    [Fact]
    public async Task DownloadUpdateCommand_OpenFails_ShowsError()
    {
        _updates.DownloadUrl.Returns(new Uri("https://example.com/releases"));
        _linkOpener.OpenAsync(Arg.Any<Uri>()).ThrowsAsync(new InvalidOperationException());
        var sut = CreateSut();

        await sut.DownloadUpdateCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe("No se ha podido abrir el enlace de descarga.");
    }

    [Fact]
    public async Task RefreshCommand_StreakLoaded_SavesSnapshotAndEnsuresSchedule()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _reminderStore.Settings = new ReminderSettings(true, ReminderSettings.DefaultTime);
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        _reminderStore.Snapshot.ShouldNotBeNull().AnsweredToday.ShouldBe(7);
        _scheduler.Received().Schedule(Arg.Any<DateTimeOffset>());
    }

    [Fact]
    public async Task RefreshCommand_StreakLoaded_LiftsReminderSuspension()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _reminderStore.Suspended = true;
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        _reminderStore.Suspended.ShouldBeFalse();
    }

    [Fact]
    public async Task StartQuizCommand_NoSelectedExam_NavigatesToExams()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns((SelectedExam?)null);
        var sut = CreateSut();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Exams);
    }

    [Fact]
    public async Task StartQuizCommand_SelectedExamOfAnotherUser_NavigatesToExams()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u2").Returns(new SelectedExam(Guid.NewGuid(), "Other"));
        var sut = CreateSut();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Exams);
    }

    [Fact]
    public async Task StartQuizCommand_SelectedExam_NavigatesToItsTopics()
    {
        var examId = Guid.NewGuid();
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns(new SelectedExam(examId, "Programador C1"));
        var sut = CreateSut();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Topics,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.ExamId] == examId && (string)q[QueryKeys.ExamName] == "Programador C1"));
    }

    [Fact]
    public async Task OnAppearingAsync_SelectedExam_ShowsItsName()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns(new SelectedExam(Guid.NewGuid(), "Programador C1"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.SelectedExamName.ShouldBe("Programador C1");
        sut.HasSelectedExam.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_NoSelectedExam_HidesExamName()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns((SelectedExam?)null);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.SelectedExamName.ShouldBeNull();
        sut.HasSelectedExam.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_ApiResponds_SetsVersion()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.ApiVersion.ShouldBe("0.1.0");
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_ApiUnreachable_SetsError()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.ApiVersion.ShouldBeNull();
        sut.HasError.ShouldBeTrue();
        sut.ErrorMessage.ShouldBe(ApiErrorMessages.Unreachable);
    }

    [Fact]
    public async Task RefreshCommand_AfterError_ClearsPreviousError()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<VersionResponse>(new HttpRequestException()),
                _ => Task.FromResult(new VersionResponse("0.1.0")));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);
        sut.HasError.ShouldBeTrue();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeFalse();
        sut.ErrorMessage.ShouldBeNull();
        sut.ApiVersion.ShouldBe("0.1.0");
    }

    [Fact]
    public async Task RefreshCommand_WhileBusy_CannotExecute()
    {
        var gate = new TaskCompletionSource<VersionResponse>();
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = CreateSut();

        var running = sut.RefreshCommand.ExecuteAsync(null);

        sut.RefreshCommand.CanExecute(null).ShouldBeFalse();

        gate.SetResult(new VersionResponse("0.1.0"));
        await running;

        sut.RefreshCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_CalledTwice_LoadsOnce()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();
        await sut.OnAppearingAsync();

        await _api.Received(1).GetVersionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnAppearingAsync_AfterError_RetriesLoad()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<VersionResponse>(new HttpRequestException()),
                _ => Task.FromResult(new VersionResponse("0.1.0")));
        var sut = CreateSut();

        await sut.OnAppearingAsync();
        sut.HasError.ShouldBeTrue();

        await sut.OnAppearingAsync();

        sut.HasError.ShouldBeFalse();
        sut.ApiVersion.ShouldBe("0.1.0");
        await _api.Received(2).GetVersionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnAppearingAsync_WhileRefreshing_DoesNotStartSecondRequest()
    {
        var gate = new TaskCompletionSource<VersionResponse>();
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = CreateSut();

        var first = sut.OnAppearingAsync();
        await sut.OnAppearingAsync();

        gate.SetResult(new VersionResponse("0.1.0"));
        await first;

        await _api.Received(1).GetVersionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IsBusy_DuringRequest_IsTrueAndResetsAfter()
    {
        var gate = new TaskCompletionSource<VersionResponse>();
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = CreateSut();

        var running = sut.RefreshCommand.ExecuteAsync(null);
        sut.IsBusy.ShouldBeTrue();

        gate.SetResult(new VersionResponse("0.1.0"));
        await running;

        sut.IsBusy.ShouldBeFalse();
    }

    // ---- Estudiar hoy card ----

    private static readonly Guid ExamA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private async Task<HomeViewModel> LoadedAsync()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);
        return sut;
    }

    private static QuizResponse NewQuiz(Guid id) => new(id, ExamA, null, "SpacedReview", DateTimeOffset.UtcNow, null, 0, 0, []);

    private static async Task<ApiException> ProblemAsync(HttpStatusCode status, string body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/v1/quizzes");
        using var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/problem+json") };
        return await ApiException.Create(request, HttpMethod.Post, response, new RefitSettings());
    }

    private static DailySessionResponse Session(
        int due = 0,
        int mistakes = 0,
        int unseen = 0,
        int practice = 0,
        bool goalMet = false,
        Guid? examId = null) =>
        new(
            examId ?? ExamA,
            new DateOnly(2026, 11, 20),
            due + mistakes + unseen + practice,
            due + mistakes + unseen + practice,
            due,
            mistakes,
            unseen,
            practice,
            10,
            goalMet ? 10 : 3,
            goalMet,
            []);

    private void GivenSession(DailySessionResponse? session)
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns(new SelectedExam(ExamA, "Programador C1"));
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        if (session is not null)
        {
            _api.GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(session);
        }
    }

    [Fact]
    public async Task RefreshCommand_DailySession_ShowsCardWithBreakdownAndDescription()
    {
        GivenSession(Session(due: 12, mistakes: 5, unseen: 8, practice: 3));
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeTrue();
        sut.DailySessionCountText.ShouldBe("28 preguntas");
        sut.DailySessionBreakdownText.ShouldBe("12 repasos · 5 falladas · 8 nuevas · 3 de refuerzo");
        sut.DailySessionDescription.ShouldBe("Estudiar hoy: 28 preguntas. 12 repasos, 5 falladas, 8 nuevas y 3 de refuerzo.");
        sut.IsDailySessionGoalMet.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_DailySession_SavesDueReviewsForTheWidget()
    {
        GivenSession(Session(due: 12, mistakes: 5));

        await LoadedAsync();

        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":12");
        _preferences.Values["widget.due-reviews"].ShouldContain(ExamA.ToString());
        _widgetUpdater.Received().RequestUpdate();
    }

    [Fact]
    public async Task OnAppearingAsync_PendingDailySessionAction_StartsTheSession()
    {
        GivenSession(Session(due: 2));
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(NewQuiz(Guid.NewGuid()));
        _launchActions.Request(LaunchAction.DailySession);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        await _api.Received(1).CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>());
        _launchActions.TryTake(out _).ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_PendingActionWithoutSelectedExam_DoesNotStartAndConsumesIt()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns((SelectedExam?)null);
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _launchActions.Request(LaunchAction.DailySession);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        await _api.DidNotReceive().CreateDailySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        _launchActions.TryTake(out _).ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_DailySessionGoalMet_ShowsGoalMetLine()
    {
        GivenSession(Session(unseen: 10, goalMet: true));
        var sut = await LoadedAsync();

        sut.IsDailySessionGoalMet.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshCommand_DailySessionWithoutQuestions_HidesCard()
    {
        GivenSession(Session());
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_DailySessionFails_HidesCardWithoutMessage()
    {
        GivenSession(null);
        _api.GetDailySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeFalse();
        sut.HasDailySessionError.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_NoSelectedExam_HidesDailySessionWithoutCallingTheApi()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns((SelectedExam?)null);
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeFalse();
        await _api.DidNotReceive().GetDailySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshCommand_DailySession_SavesTheOfflineCopy()
    {
        var session = Session(due: 2);
        GivenSession(session);
        await LoadedAsync();

        await _offline.Quizzes.Received(1).SaveDailySessionAsync(ExamA, session, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshCommand_SavingTheCopyFails_StillShowsTheCard()
    {
        GivenSession(Session(due: 2));
        _offline.Quizzes.SaveDailySessionAsync(Arg.Any<Guid>(), Arg.Any<DailySessionResponse>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_DailySessionConnectivityFailure_ShowsTheOfflineSession()
    {
        GivenSession(null);
        _api.GetDailySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(Session(mistakes: 1, practice: 4));
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeTrue();
        sut.DailySessionBreakdownText.ShouldBe("1 fallada · 4 de refuerzo");
    }

    [Fact]
    public async Task RefreshCommand_DailySessionConnectivityFailureWithoutCopy_HidesCard()
    {
        GivenSession(null);
        _api.GetDailySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns((DailySessionResponse?)null);
        var sut = await LoadedAsync();

        sut.HasDailySession.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_AlreadyLoaded_ReloadsTheDailySession()
    {
        GivenSession(Session(due: 1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OnAppearingAsync();

        await _api.Received(2).GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartDailySessionCommand_Online_CreatesTheSessionAndNavigates()
    {
        var quizId = Guid.NewGuid();
        GivenSession(Session(due: 3));
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(NewQuiz(quizId));
        var sut = await LoadedAsync();

        await sut.StartDailySessionCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.QuizId] == quizId && (string)q[QueryKeys.QuizTitle] == "Estudiar hoy"));
        sut.HasDailySessionError.ShouldBeFalse();
        sut.StartDailySessionCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task StartDailySessionCommand_WhileCreating_IsDisabledAndIgnoresASecondTap()
    {
        var gate = new TaskCompletionSource<QuizResponse>();
        GivenSession(Session(due: 3));
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = await LoadedAsync();

        var first = sut.StartDailySessionCommand.ExecuteAsync(null);
        sut.StartDailySessionCommand.CanExecute(null).ShouldBeFalse();
        await sut.StartDailySessionCommand.ExecuteAsync(null);
        gate.SetResult(NewQuiz(Guid.NewGuid()));
        await first;

        await _api.Received(1).CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>());
        sut.StartDailySessionCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task StartDailySessionCommand_NoQuestions422_ShowsMessageAndReloadsTheCard()
    {
        GivenSession(Session(due: 3));
        var sut = await LoadedAsync();
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync(HttpStatusCode.UnprocessableEntity, """{"title":"No hay preguntas disponibles para estudiar hoy.","code":"daily_session.no_questions"}"""));
        _api.GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(Session());

        await sut.StartDailySessionCommand.ExecuteAsync(null);

        sut.HasDailySession.ShouldBeFalse();
        await _api.Received(2).GetDailySessionAsync(ExamA, Arg.Any<CancellationToken>());
        await _navigation.DidNotReceive().GoToAsync(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task StartDailySessionCommand_OtherError_ShowsMessageAndKeepsCard()
    {
        GivenSession(Session(due: 3));
        var sut = await LoadedAsync();
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync(HttpStatusCode.InternalServerError, """{"title":"Fallo"}"""));

        await sut.StartDailySessionCommand.ExecuteAsync(null);

        sut.HasDailySessionError.ShouldBeTrue();
        sut.HasDailySession.ShouldBeTrue();
        sut.StartDailySessionCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task StartDailySessionCommand_ConnectivityFailure_FallsBackToTheOfflineSession()
    {
        var quizId = Guid.NewGuid();
        GivenSession(Session(due: 3));
        var sut = await LoadedAsync();
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).Returns(NewQuiz(quizId));

        await sut.StartDailySessionCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.QuizId] == quizId && (string)q[QueryKeys.QuizTitle] == "Estudiar hoy"));
        sut.HasDailySessionError.ShouldBeFalse();
    }

    [Fact]
    public async Task StartDailySessionCommand_OfflineWithoutCopy_ShowsTheOfflineMessage()
    {
        GivenSession(Session(due: 3));
        var sut = await LoadedAsync();
        _api.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.CreateDailySessionAsync(ExamA, Arg.Any<CancellationToken>())
            .ThrowsAsync(new OfflineQuizException(OfflineQuizException.DailySessionNeedsConnection));

        await sut.StartDailySessionCommand.ExecuteAsync(null);

        sut.DailySessionErrorMessage.ShouldBe("Para estudiar hoy sin conexión, abre antes Inicio con conexión.");
        await _navigation.DidNotReceive().GoToAsync(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task RefreshCommand_NoLongerLoadsTheDueReviews()
    {
        GivenSession(Session(due: 1));
        await LoadedAsync();

        await _api.DidNotReceive().GetDueReviewsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public void For_DailySessionSummary_UsesTheDailySessionTitle()
    {
        var quiz = new QuizSummaryResponse(Guid.NewGuid(), ExamA, null, null, "DailySession", DateTimeOffset.UtcNow, null, 5, 1, 0);

        QuizTitles.For(quiz).ShouldBe("Estudiar hoy");
    }

    [Fact]
    public void For_RetakeSummary_UsesTheRetakeTitle()
    {
        var quiz = new QuizSummaryResponse(Guid.NewGuid(), ExamA, Guid.NewGuid(), "Tema 1", "Retake", DateTimeOffset.UtcNow, null, 5, 1, 0);

        QuizTitles.For(quiz).ShouldBe("Test repetido");
    }

    [Fact]
    public void For_SpacedReviewSummary_UsesTheReviewTitle()
    {
        var quiz = new QuizSummaryResponse(Guid.NewGuid(), ExamA, null, null, "SpacedReview", DateTimeOffset.UtcNow, null, 5, 1, 0);

        QuizTitles.For(quiz).ShouldBe("Repaso de hoy");
    }

    [Fact]
    public void Deserialize_DueReviewSummaryJson_MapsExams()
    {
        const string json = """{"total":3,"exams":[{"examId":"11111111-1111-1111-1111-111111111111","examName":"Programador C1","count":3}]}""";

        var summary = JsonSerializer.Deserialize(json, ApiJsonContext.Default.DueReviewSummaryResponse);

        summary.ShouldNotBeNull();
        summary.Total.ShouldBe(3);
        summary.Exams.Single().ExamName.ShouldBe("Programador C1");
    }

    [Fact]
    public async Task OnAppearingAsync_OtherUserSignedIn_ClearsPreviousUserData()
    {
        _auth.UserId.Returns("u1");
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.HasStreak.ShouldBeTrue();
        sut.HasLevel.ShouldBeTrue();

        _auth.UserId.Returns("u2");
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        await sut.OnAppearingAsync();

        sut.HasStreak.ShouldBeFalse();
        sut.HasLevel.ShouldBeFalse();
        sut.StreakText.ShouldBeEmpty();
        sut.GoalProgressText.ShouldBeEmpty();
        sut.LevelTitleText.ShouldBeEmpty();
        sut.HasUnfinishedQuiz.ShouldBeFalse();
        sut.HasDailySession.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_SameUserAppearsAgain_KeepsDataWhileReloading()
    {
        _auth.UserId.Returns("u1");
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        var pending = new TaskCompletionSource<StreakResponse>();
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(pending.Task);

        var reload = sut.OnAppearingAsync();

        sut.HasStreak.ShouldBeTrue();
        sut.HasLevel.ShouldBeTrue();
        pending.SetResult(StreakWith());
        await reload;
    }

    // ---- Study plan card ----

    private static StudyPlanResponse Plan(DateOnly? examDate, int? daysLeft, int? suggested, int pending = 40, int dailyGoal = 10) =>
        new(Guid.NewGuid(), new DateOnly(2026, 11, 20), examDate, daysLeft, suggested, dailyGoal, 100, 100 - pending, pending, 60, 40, "Medium", []);

    private void GivenPlan(StudyPlanResponse plan, Guid? examId = null)
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns(new SelectedExam(examId ?? Guid.NewGuid(), "Programador C1"));
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.GetStudyPlanAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(plan);
    }

    [Fact]
    public async Task RefreshCommand_PlanWithoutDate_ShowsInvitationAndSetDateButton()
    {
        GivenPlan(Plan(null, null, null));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasStudyPlan.ShouldBeTrue();
        sut.HasExamDate.ShouldBeFalse();
        sut.HasNoExamDate.ShouldBeTrue();
        sut.ExamDateButtonText.ShouldBe("Poner fecha");
        sut.HasExamGoalText.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_PlanWithDate_ShowsCountdownAndGoal()
    {
        GivenPlan(Plan(new DateOnly(2026, 12, 20), 30, 2, pending: 40));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasStudyPlan.ShouldBeTrue();
        sut.HasExamDate.ShouldBeTrue();
        sut.ExamCountdownText.ShouldBe("Faltan 30 días");
        sut.ExamGoalText.ShouldBe("Para ver las 40 preguntas pendientes a tiempo: unas 2 al día.");
        sut.ExamDateButtonText.ShouldBe("Cambiar fecha");
    }

    [Fact]
    public async Task RefreshCommand_SuggestedGoalAboveCurrent_MentionsSettings()
    {
        GivenPlan(Plan(new DateOnly(2026, 11, 30), 10, 15, pending: 150, dailyGoal: 10));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.ExamGoalText.ShouldBe("Para ver las 150 preguntas pendientes a tiempo: unas 15 al día. Tu objetivo actual es 10: puedes subirlo en Ajustes.");
    }

    [Fact]
    public async Task RefreshCommand_DatePassed_OffersChangeDate()
    {
        GivenPlan(Plan(new DateOnly(2026, 11, 10), -10, null));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.ExamCountdownText.ShouldBe("Tu examen ya pasó. ¿Tienes nueva fecha?");
        sut.ExamDateButtonText.ShouldBe("Cambiar fecha");
        sut.HasExamGoalText.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_PlanFails_HidesCardWithoutError()
    {
        GivenPlan(Plan(null, null, null));
        _api.GetStudyPlanAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasStudyPlan.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
        sut.HasStreak.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshCommand_NoSelectedExam_HidesCardWithoutCallingTheApi()
    {
        _auth.UserId.Returns("u1");
        _selectedExams.Find("u1").Returns((SelectedExam?)null);
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasStudyPlan.ShouldBeFalse();
        await _api.DidNotReceive().GetStudyPlanAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnAppearingAsync_AlreadyLoaded_ReloadsThePlan()
    {
        GivenPlan(Plan(null, null, null));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OnAppearingAsync();

        await _api.Received(2).GetStudyPlanAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OpenExamDateCommand_WithDate_NavigatesWithExamAndDate()
    {
        var examId = Guid.NewGuid();
        GivenPlan(Plan(new DateOnly(2026, 12, 20), 30, 2), examId);
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);

        await sut.OpenExamDateCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.ExamDate,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                (Guid)p[QueryKeys.ExamId] == examId
                && (string)p[QueryKeys.ExamName] == "Programador C1"
                && (string)p[QueryKeys.ExamDate] == "2026-12-20"
                && (string)p[QueryKeys.Today] == "2026-11-20"));
    }

    [Fact]
    public async Task OpenExamDateCommand_WithoutDate_NavigatesWithoutDate()
    {
        GivenPlan(Plan(null, null, null));
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);

        await sut.OpenExamDateCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.ExamDate,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => !p.ContainsKey(QueryKeys.ExamDate) && (string)p[QueryKeys.Today] == "2026-11-20"));
    }

    [Fact]
    public async Task RefreshCommand_DueReviews_ShowsFlashcardsButtonWithCount()
    {
        GivenSession(Session(due: 12, unseen: 3));

        var sut = await LoadedAsync();

        sut.ShowFlashcardsButton.ShouldBeTrue();
        sut.FlashcardsButtonText.ShouldBe("Repasar 12 pendientes con tarjetas");
    }

    [Fact]
    public async Task RefreshCommand_NoDueReviews_HidesFlashcardsButton()
    {
        GivenSession(Session(unseen: 5));

        var sut = await LoadedAsync();

        sut.ShowFlashcardsButton.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_DueReviewsOffline_HidesFlashcardsButton()
    {
        GivenSession(Session(due: 4));
        var sut = await LoadedAsync();
        sut.ShowFlashcardsButton.ShouldBeTrue();

        _offline.Network.HasInternet.Returns(false);
        _offline.State.ReportConnectivityFailure();

        sut.ShowFlashcardsButton.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenFlashcardsCommand_DueReviews_NavigatesWithDueSourceAndCappedCount()
    {
        GivenSession(Session(due: 250));
        var sut = await LoadedAsync();

        await sut.OpenFlashcardsCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Flashcards,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                (Guid)p[QueryKeys.ExamId] == ExamA
                && !p.ContainsKey(QueryKeys.TopicId)
                && (FlashcardSource)p[QueryKeys.FlashcardSource] == FlashcardSource.Due
                && (int)p[QueryKeys.FlashcardCount] == 100
                && (string)p[QueryKeys.QuizTitle] == "Tarjetas: repaso de hoy"));
    }

    [Fact]
    public async Task OpenFlashcardsCommand_FewDueReviews_UsesTheDueCountAsDeckSize()
    {
        GivenSession(Session(due: 7, mistakes: 2));
        var sut = await LoadedAsync();

        await sut.OpenFlashcardsCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Flashcards,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (int)p[QueryKeys.FlashcardCount] == 7));
    }
}
