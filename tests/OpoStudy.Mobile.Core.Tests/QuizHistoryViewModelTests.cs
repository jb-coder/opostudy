using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.QuizHistory;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class QuizHistoryViewModelTests
{
    private const int PageSize = 20;

    // Noon in the local time zone: the displayed date is the same in every zone the tests run in.
    private static readonly DateTimeOffset Started = new(new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Local));

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private readonly ISelectedExamStore _selectedExams = Substitute.For<ISelectedExamStore>();

    private readonly OfflineDoubles _offline = new();

    private QuizHistoryViewModel CreateSut() =>
        new(_api, _navigation, _auth, _selectedExams, _offline.State, Substitute.For<IScreenReaderAnnouncer>(), NullLogger<QuizHistoryViewModel>.Instance);

    private static QuizSummaryResponse Quiz(
        string mode = "Random",
        string? topicTitle = null,
        DateTimeOffset? finishedAt = null,
        int questions = 10,
        int correct = 0,
        int incorrect = 0) =>
        new(Guid.NewGuid(), Guid.NewGuid(), null, topicTitle, mode, Started, finishedAt, questions, correct, incorrect);

    private static List<QuizSummaryResponse> Page(int count) => [.. Enumerable.Range(0, count).Select(_ => Quiz())];

    private void GivenPage(int skip, List<QuizSummaryResponse> page) =>
        _api.GetQuizzesAsync(skip, PageSize, true, Arg.Any<CancellationToken>()).Returns(page);

    [Fact]
    public async Task OnAppearingAsync_Online_LoadsTheFirstPageWithStartedOnly()
    {
        var page = Page(3);
        GivenPage(0, page);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Items.Select(i => i.Id).ShouldBe(page.Select(q => q.Id));
        sut.IsEmpty.ShouldBeFalse();
        sut.CanLoadMore.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_FullPage_CanLoadMore()
    {
        GivenPage(0, Page(PageSize));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.CanLoadMore.ShouldBeTrue();
    }

    [Fact]
    public async Task LoadMoreCommand_AfterAFullPage_AsksForTheNextSkipAndAppends()
    {
        GivenPage(0, Page(PageSize));
        var second = Page(2);
        GivenPage(PageSize, second);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LoadMoreCommand.ExecuteAsync(null);

        sut.Items.Count.ShouldBe(PageSize + 2);
        sut.CanLoadMore.ShouldBeFalse();
        await _api.Received(1).GetQuizzesAsync(PageSize, PageSize, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoadMoreCommand_PageWithAlreadyShownQuiz_SkipsItAndKeepsTheServerOffset()
    {
        var first = Page(PageSize);
        GivenPage(0, first);
        // A quiz started between pages pushes the last one of the first page into the second.
        List<QuizSummaryResponse> second = [first[^1], .. Page(PageSize - 1)];
        GivenPage(PageSize, second);
        GivenPage(PageSize * 2, Page(1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LoadMoreCommand.ExecuteAsync(null);
        await sut.LoadMoreCommand.ExecuteAsync(null);

        sut.Items.Count.ShouldBe(PageSize * 2);
        sut.Items.Select(i => i.Id).ShouldBeUnique();
        await _api.Received(1).GetQuizzesAsync(PageSize * 2, PageSize, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoadMoreCommand_Offline_KeepsItemsAndShowsConnectionMessage()
    {
        GivenPage(0, Page(PageSize));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _offline.State.ReportConnectivityFailure();

        await sut.LoadMoreCommand.ExecuteAsync(null);

        sut.Items.Count.ShouldBe(PageSize);
        sut.ErrorMessage.ShouldBe(QuizHistoryTexts.NeedsConnection);
        await _api.DidNotReceive().GetQuizzesAsync(PageSize, PageSize, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoadMoreCommand_ConnectivityFailure_KeepsItemsAndShowsConnectionMessage()
    {
        GivenPage(0, Page(PageSize));
        _api.GetQuizzesAsync(PageSize, PageSize, true, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LoadMoreCommand.ExecuteAsync(null);

        sut.Items.Count.ShouldBe(PageSize);
        sut.ErrorMessage.ShouldBe(QuizHistoryTexts.NeedsConnection);
    }

    [Fact]
    public async Task LoadMoreCommand_ServerError_KeepsItemsAndShowsError()
    {
        GivenPage(0, Page(PageSize));
        _api.GetQuizzesAsync(PageSize, PageSize, true, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LoadMoreCommand.ExecuteAsync(null);

        sut.Items.Count.ShouldBe(PageSize);
        sut.HasError.ShouldBeTrue();
        sut.CanLoadMore.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_NoQuizzes_ShowsTheEmptyState()
    {
        GivenPage(0, []);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsEmpty.ShouldBeTrue();
        sut.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_ShowsNeedsConnectionWithoutCallingTheApi()
    {
        _offline.State.ReportConnectivityFailure();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.NeedsConnection.ShouldBeTrue();
        sut.IsEmpty.ShouldBeFalse();
        await _api.DidNotReceiveWithAnyArgs().GetQuizzesAsync(default, default, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task OnAppearingAsync_ConnectivityFailure_ShowsNeedsConnection()
    {
        _api.GetQuizzesAsync(0, PageSize, true, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.NeedsConnection.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_ServerError_ShowsErrorMessage()
    {
        _api.GetQuizzesAsync(0, PageSize, true, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasError.ShouldBeTrue();
        sut.IsEmpty.ShouldBeFalse();
        sut.NeedsConnection.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenCommand_Item_NavigatesToTheQuizWithItsId()
    {
        var quiz = Quiz();
        GivenPage(0, [quiz]);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Items[0]);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.QuizId] == quiz.Id));
    }

    [Fact]
    public async Task StartQuizCommand_WithoutSelectedExam_OpensTheExams()
    {
        var sut = CreateSut();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Exams);
    }

    [Fact]
    public void QuizHistoryItem_FinishedQuiz_ShowsDateScoreAndFinishedStatus()
    {
        var item = new QuizHistoryItem(Quiz(topicTitle: "Tema 1", finishedAt: Started.AddMinutes(5), correct: 7, incorrect: 3));

        item.Title.ShouldBe("Tema 1");
        item.DateText.ShouldBe("24 nov 2026");
        item.ScoreText.ShouldBe("7 aciertos · 3 fallos");
        item.StatusText.ShouldBe("Terminado");
        item.DetailText.ShouldBe("24 nov 2026 · 7 aciertos · 3 fallos · Terminado");
    }

    [Fact]
    public void QuizHistoryItem_QuizInProgress_ShowsAnsweredOfTotal()
    {
        var item = new QuizHistoryItem(Quiz(questions: 10, correct: 1, incorrect: 2));

        item.StatusText.ShouldBe("En curso · 3 de 10 respondidas");
        item.IsFinished.ShouldBeFalse();
    }

    [Fact]
    public void QuizHistoryItem_SingleAnswers_UsesTheSingular()
    {
        var item = new QuizHistoryItem(Quiz(correct: 1, incorrect: 1));

        item.ScoreText.ShouldBe("1 acierto · 1 fallo");
    }
}
