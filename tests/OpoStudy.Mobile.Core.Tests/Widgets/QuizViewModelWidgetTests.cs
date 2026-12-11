using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Reviews;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Widgets;

public sealed class QuizViewModelWidgetTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly FakePreferencesStore _preferences = new();

    private readonly FakeReminderStore _store = new();

    private readonly Guid _quizId = Guid.NewGuid();

    private readonly Guid _examId = Guid.NewGuid();

    private QuizViewModel CreateSut()
    {
        var widget = ReminderTestSupport.CreateWidget(_store, _preferences);
        var sut = new QuizViewModel(
            _api,
            Substitute.For<INavigationService>(),
            Substitute.For<IDialogService>(),
            Substitute.For<IScreenReaderAnnouncer>(),
            ReminderTestSupport.CreateService(_store, widget: widget),
            widget,
            _offline.Quizzes,
            _offline.Synchronizer,
            _offline.State,
            Substitute.For<IExternalLinkOpener>(),
            new FakeAppLifecycle(),
            TimeProvider.System,
            Substitute.For<IPracticalCaseClockStore>(),
            Substitute.For<IQuestionNoteStore>(),
            NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId, [QueryKeys.QuizTitle] = "Test" });
        return sut;
    }

    private void GivenWidgetShows(Guid examId, bool signedIn = true)
    {
        _store.Snapshot = signedIn ? new ReminderSnapshot(DateOnly.FromDateTime(DateTime.Now), 3, 10, false, 1) : null;
        _preferences.Values["widget.due-reviews"] = $"{{\"Date\":\"{DateTime.Now:yyyy-MM-dd}\",\"Count\":1,\"ExamId\":\"{examId}\"}}";
    }

    private void GivenFinishedQuiz()
    {
        var optionId = Guid.NewGuid();
        var question = new QuizQuestionResponse(
            Guid.NewGuid(),
            1,
            "Statement",
            [new QuizOptionResponse(optionId, 1, "Option")],
            new AnswerFeedback(optionId, true, optionId, "Explanation", "Art. 1 CE", null),
            false,
            null);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(_quizId, _examId, null, "Random", DateTimeOffset.UtcNow, null, 1, 0, [question]));
    }

    [Fact]
    public async Task OnAppearingAsync_QuizFinished_SavesTheDueCountOfTheExam()
    {
        GivenFinishedQuiz();
        _api.GetDueReviewsAsync(Arg.Any<CancellationToken>()).Returns(new DueReviewSummaryResponse(
            9,
            [new ExamDueReviewsResponse(Guid.NewGuid(), "Other", 2), new ExamDueReviewsResponse(_examId, "Programador C1", 7)]));
        GivenWidgetShows(_examId);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsFinished.ShouldBeTrue();
        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":7");
    }

    [Fact]
    public async Task OnAppearingAsync_ExamNotListed_SavesZero()
    {
        GivenFinishedQuiz();
        GivenWidgetShows(Guid.NewGuid());
        _api.GetDueReviewsAsync(Arg.Any<CancellationToken>()).Returns(new DueReviewSummaryResponse(0, []));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":0");
    }

    [Fact]
    public async Task OnAppearingAsync_DueReviewsFail_StillShowsTheSummary()
    {
        GivenFinishedQuiz();
        GivenWidgetShows(_examId);
        _api.GetDueReviewsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsFinished.ShouldBeTrue();
        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":1");
    }

    [Fact]
    public async Task OnAppearingAsync_SignedOutBeforeTheReply_DoesNotSave()
    {
        GivenFinishedQuiz();
        GivenWidgetShows(_examId, signedIn: false);
        _api.GetDueReviewsAsync(Arg.Any<CancellationToken>()).Returns(new DueReviewSummaryResponse(1, [new ExamDueReviewsResponse(_examId, "A", 8)]));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        _preferences.Values["widget.due-reviews"].ShouldContain("\"Count\":1");
    }
}
