using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class TopicsFlashcardsViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly Guid _examId = Guid.NewGuid();

    private readonly TopicResponse _topic1 = new(Guid.NewGuid(), 1, "Tema 1. A", null, 10);

    private async Task<TopicsViewModel> LoadedAsync(int mistakes = 0)
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).Returns([_topic1]);
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(new MistakeSummaryResponse(
            mistakes,
            mistakes > 0 ? [new TopicMistakeCountResponse(_topic1.Id, mistakes, [])] : []));
        var sut = new TopicsViewModel(
            _api,
            _navigation,
            Substitute.For<ISelectedExamStore>(),
            _offline.Content,
            _offline.Quizzes,
            _offline.State,
            Substitute.For<IScreenReaderAnnouncer>(),
            Substitute.For<IQuestionNoteStore>(), NullLogger<TopicsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        await sut.OnAppearingAsync();
        return sut;
    }

    [Fact]
    public async Task StartTopicQuizCommand_FlashcardMode_NavigatesToFlashcardsOfTheTopic()
    {
        var sut = await LoadedAsync();
        sut.SelectedQuestionCount = 20;
        sut.FlashcardMode = true;

        await sut.StartTopicQuizCommand.ExecuteAsync(sut.Topics[0]);

        await _api.DidNotReceive().CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(
            Routes.Flashcards,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                (Guid)p[QueryKeys.ExamId] == _examId
                && (Guid)p[QueryKeys.TopicId] == _topic1.Id
                && (FlashcardSource)p[QueryKeys.FlashcardSource] == FlashcardSource.All
                && (int)p[QueryKeys.FlashcardCount] == 20
                && (string)p[QueryKeys.QuizTitle] == "Tarjetas: Tema 1. A"));
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task StartTopicQuizCommand_FlashcardModeAndBookmarked_UsesBookmarkedSource()
    {
        var sut = await LoadedAsync();
        sut.FlashcardMode = true;
        sut.BookmarkedOnly = true;

        await sut.StartTopicQuizCommand.ExecuteAsync(sut.Topics[0]);

        await _navigation.Received(1).GoToAsync(
            Routes.Flashcards,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                (FlashcardSource)p[QueryKeys.FlashcardSource] == FlashcardSource.Bookmarked
                && (string)p[QueryKeys.QuizTitle] == "Tarjetas: preguntas marcadas"));
    }

    [Fact]
    public async Task StartRandomQuizCommand_FlashcardMode_NavigatesToFlashcardsOfTheWholeExam()
    {
        var sut = await LoadedAsync();
        sut.FlashcardMode = true;

        await sut.StartRandomQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Flashcards,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                !p.ContainsKey(QueryKeys.TopicId)
                && (FlashcardSource)p[QueryKeys.FlashcardSource] == FlashcardSource.All
                && (int)p[QueryKeys.FlashcardCount] == 10
                && (string)p[QueryKeys.QuizTitle] == "Tarjetas: todo el temario"));
    }

    [Fact]
    public async Task FlashcardMode_Enabled_ChangesRandomRowTexts()
    {
        var sut = await LoadedAsync();

        sut.FlashcardMode = true;

        sut.RandomCardTitle.ShouldBe("Tarjetas de todo el temario");
        sut.BookmarkedOnly = true;
        sut.RandomCardTitle.ShouldBe("Tarjetas de preguntas marcadas");
        sut.FlashcardMode = false;
        sut.RandomCardTitle.ShouldBe("Preguntas marcadas");
    }

    [Fact]
    public async Task FlashcardMode_Enabled_TurnsOffAndDisablesMistakesOnly()
    {
        var sut = await LoadedAsync(mistakes: 3);
        sut.MistakesOnly = true;
        sut.CanReviewMistakes.ShouldBeTrue();

        sut.FlashcardMode = true;

        sut.MistakesOnly.ShouldBeFalse();
        sut.CanReviewMistakes.ShouldBeFalse();
        sut.FlashcardMode = false;
        sut.CanReviewMistakes.ShouldBeTrue();
    }

    [Fact]
    public async Task StartTopicQuizCommand_FlashcardModeOffline_ShowsNeedsConnectionAndDoesNotNavigate()
    {
        var sut = await LoadedAsync();
        sut.FlashcardMode = true;
        _offline.Network.HasInternet.Returns(false);

        await sut.StartTopicQuizCommand.ExecuteAsync(sut.Topics[0]);

        sut.ErrorMessage.ShouldBe("El modo tarjeta necesita conexión.");
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task StartTopicQuizCommand_FlashcardModeOff_StillCreatesAQuiz()
    {
        var sut = await LoadedAsync();
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(Guid.NewGuid(), _examId, _topic1.Id, "Topic", DateTimeOffset.UtcNow, null, 0, 0, []));

        await sut.StartTopicQuizCommand.ExecuteAsync(sut.Topics[0]);

        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>>());
    }
}
