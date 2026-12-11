using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.SystemInfo;
using OpoStudy.Contracts.Users;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class HomeUnfinishedQuizViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly FakeTimeProvider _time = new();

    public HomeUnfinishedQuizViewModelTests()
    {
        _api.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionResponse("0.1.0"));
        _api.GetMeAsync(Arg.Any<CancellationToken>())
            .Returns(new UserProfileResponse(Guid.NewGuid(), new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero), null, 10, _time.LocalTimeZone.Id, 90));
        _api.GetStreakAsync(Arg.Any<CancellationToken>()).Returns(new StreakResponse(10, new DateOnly(2026, 11, 20), 0, false, 0, 0, [], 0, 2, 200, 0));
        _api.GetLevelAsync(Arg.Any<CancellationToken>()).Returns(new LevelResponse(1, 0, 0, 100, 0, 0));
    }

    private HomeViewModel CreateSut() =>
        new(_api, _navigation, _auth, Substitute.For<ISelectedExamStore>(), _dialogs, _time, ReminderTestSupport.CreateService(), ReminderTestSupport.CreateWidget(), new LaunchActionQueue(TimeProvider.System), _offline.Quizzes, _offline.Synchronizer, _offline.State, Substitute.For<IScreenReaderAnnouncer>(), Substitute.For<OpoStudy.Mobile.Core.Updates.IAppUpdateService>(), Substitute.For<IExternalLinkOpener>(), NullLogger<HomeViewModel>.Instance);

    private static QuizSummaryResponse Summary(string mode, string? topicTitle, DateTimeOffset? finishedAt, int correct, int incorrect, int total = 10) =>
        new(Guid.NewGuid(), Guid.NewGuid(), topicTitle is null ? null : Guid.NewGuid(), topicTitle, mode, DateTimeOffset.UtcNow, finishedAt, total, correct, incorrect);

    private void GivenLatest(QuizSummaryResponse? quiz) =>
        _api.GetQuizzesAsync(0, 1, Arg.Any<CancellationToken>()).Returns(quiz is null ? [] : [quiz]);

    [Theory]
    [InlineData("ByTopic", "Tema 1. A", "Tema 1. A")]
    [InlineData("Random", null, "Test aleatorio")]
    [InlineData("Review", "Tema 1. A", "Repaso: Tema 1. A")]
    [InlineData("Review", null, "Repaso de falladas")]
    public async Task RefreshCommand_UnfinishedQuizWithAnswers_ShowsCardWithTitleByMode(string mode, string? topicTitle, string expectedTitle)
    {
        GivenLatest(Summary(mode, topicTitle, null, 2, 1));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasUnfinishedQuiz.ShouldBeTrue();
        sut.UnfinishedQuizTitle.ShouldBe(expectedTitle);
        sut.UnfinishedQuizProgressText.ShouldBe("3 de 10 respondidas");
    }

    [Fact]
    public async Task PrimaryActionText_UnfinishedQuiz_IsContinueTest()
    {
        GivenLatest(Summary("Random", null, null, 2, 1));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.PrimaryActionText.ShouldBe("Continuar test");
    }

    [Fact]
    public async Task PrimaryActionText_NoUnfinishedQuiz_IsStartTest()
    {
        GivenLatest(Summary("Random", null, DateTimeOffset.UtcNow, 5, 5));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.PrimaryActionText.ShouldBe("Hacer un test");
    }

    [Fact]
    public async Task PrimaryActionCommand_UnfinishedQuiz_NavigatesToTheQuiz()
    {
        var quiz = Summary("Random", null, null, 2, 1);
        GivenLatest(quiz);
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);

        await sut.PrimaryActionCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.QuizId] == quiz.Id));
    }

    [Fact]
    public async Task PrimaryActionCommand_NoUnfinishedQuiz_NavigatesToExams()
    {
        GivenLatest(null);
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);

        await sut.PrimaryActionCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Exams);
    }

    [Fact]
    public async Task RefreshCommand_FinishedQuiz_HidesCard()
    {
        GivenLatest(Summary("Random", null, DateTimeOffset.UtcNow, 5, 5));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasUnfinishedQuiz.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_UnfinishedQuizWithoutAnswers_HidesCard()
    {
        GivenLatest(Summary("Random", null, null, 0, 0));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasUnfinishedQuiz.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_NoQuizzes_HidesCard()
    {
        GivenLatest(null);
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasUnfinishedQuiz.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshCommand_QuizzesLoadFails_HidesCardWithoutError()
    {
        _api.GetQuizzesAsync(0, 1, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        sut.HasUnfinishedQuiz.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_QuizFinishedWhileAway_HidesCard()
    {
        GivenLatest(Summary("Random", null, null, 2, 1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.HasUnfinishedQuiz.ShouldBeTrue();
        GivenLatest(Summary("Random", null, DateTimeOffset.UtcNow, 5, 5));

        await sut.OnAppearingAsync();

        sut.HasUnfinishedQuiz.ShouldBeFalse();
    }

    [Fact]
    public async Task ContinueQuizCommand_Executed_NavigatesToQuizWithIdAndTitle()
    {
        var quiz = Summary("Review", "Tema 1. A", null, 1, 1);
        GivenLatest(quiz);
        var sut = CreateSut();
        await sut.RefreshCommand.ExecuteAsync(null);

        await sut.ContinueQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.QuizId] == quiz.Id && (string)p[QueryKeys.QuizTitle] == "Repaso: Tema 1. A"));
    }
}
