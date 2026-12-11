using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class TopicsOfflineMistakesViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly Guid _examId = Guid.NewGuid();

    private readonly OfflineTopicResponse _topic1 = new(Guid.NewGuid(), 1, "Tema 1. A", null, [Question(), Question()]);

    private readonly OfflineTopicResponse _topic2 = new(Guid.NewGuid(), 2, "Tema 2. B", null, [Question()]);

    private static OfflineQuestionResponse Question() =>
        new(Guid.NewGuid(), "Statement", "Explanation", "Art. 1", [new OfflineOptionResponse(Guid.NewGuid(), 1, "A", true)], null, null);

    private TopicsViewModel CreateSut()
    {
        var sut = new TopicsViewModel(_api, _navigation, Substitute.For<ISelectedExamStore>(), _offline.Content, _offline.Quizzes, _offline.State, Substitute.For<IScreenReaderAnnouncer>(), Substitute.For<IQuestionNoteStore>(), NullLogger<TopicsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private void GivenApiDown()
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Content.GetAsync(_examId, Arg.Any<CancellationToken>())
            .Returns(new OfflineContentResponse(_examId, "v1", new ExamResponse(_examId, "c1", "Programador C1", "Diputación", "C1"), [_topic1, _topic2]));
    }

    private void GivenApiUp(MistakeSummaryResponse mistakes)
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).Returns([
            new TopicResponse(_topic1.Id, 1, _topic1.Title, null, 2),
            new TopicResponse(_topic2.Id, 2, _topic2.Title, null, 1),
        ]);
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(mistakes);
    }

    private MistakeSummaryResponse KnownMistakes() => new(
        3,
        [
            new TopicMistakeCountResponse(_topic1.Id, 2, [_topic1.Questions[0].Id, _topic1.Questions[1].Id]),
            new TopicMistakeCountResponse(_topic2.Id, 1, [_topic2.Questions[0].Id]),
        ]);

    [Fact]
    public async Task OnAppearingAsync_OnlineLoad_SavesTheMistakesCopy()
    {
        var summary = KnownMistakes();
        GivenApiUp(summary);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        await _offline.Quizzes.Received(1).SaveMistakesAsync(_examId, summary, Arg.Any<CancellationToken>());
        sut.MistakesNeedConnection.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_SavingTheCopyFails_StillShowsTheMistakes()
    {
        GivenApiUp(KnownMistakes());
        _offline.Quizzes.SaveMistakesAsync(_examId, Arg.Any<MistakeSummaryResponse>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("disk"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MistakeTotal.ShouldBe(3);
        sut.CanReviewMistakes.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_OfflineWithCopy_ShowsCountsAndEnablesTheSwitch()
    {
        GivenApiDown();
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(KnownMistakes());
        var sut = CreateSut();

        await sut.OnAppearingAsync();
        sut.MistakesOnly = true;

        sut.MistakesNeedConnection.ShouldBeFalse();
        sut.CanReviewMistakes.ShouldBeTrue();
        sut.MistakeTotal.ShouldBe(3);
        sut.Topics.Select(t => t.QuestionCountText).ShouldBe(["2 falladas", "1 fallada"]);
    }

    [Fact]
    public async Task OnAppearingAsync_OfflineWithoutCopy_KeepsReviewNeedingConnection()
    {
        GivenApiDown();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.CanReviewMistakes.ShouldBeFalse();
        sut.MistakesNeedConnection.ShouldBeTrue();
        sut.MistakesHint.ShouldBe("El repaso de falladas necesita conexión.");
    }

    [Fact]
    public async Task OnAppearingAsync_OnlyMistakesCallFailsForConnectivity_FallsBackToTheCopy()
    {
        GivenApiUp(KnownMistakes());
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(KnownMistakes());
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MistakeTotal.ShouldBe(3);
        sut.MistakesNeedConnection.ShouldBeFalse();
    }

    [Fact]
    public async Task StartRandomQuizCommand_OfflineMistakesOnly_CreatesTheReviewLocally()
    {
        GivenApiDown();
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(KnownMistakes());
        var quizId = Guid.NewGuid();
        _offline.Quizzes.CreateReviewAsync(_examId, null, 10, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(quizId, _examId, null, "Review", DateTimeOffset.UtcNow, null, 0, 0, []));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.MistakesOnly = true;

        await sut.StartRandomQuizCommand.ExecuteAsync(null);

        await _offline.Quizzes.DidNotReceiveWithAnyArgs().CreateAsync(default, default, default, TestContext.Current.CancellationToken);
        await _api.DidNotReceiveWithAnyArgs().CreateQuizAsync(default!, TestContext.Current.CancellationToken);
        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>?>(q => (Guid)q![QueryKeys.QuizId] == quizId && (string)q[QueryKeys.QuizTitle] == "Repaso de falladas"));
    }

    [Fact]
    public async Task StartTopicQuizCommand_OfflineMistakesOnly_CreatesTheTopicReviewLocally()
    {
        GivenApiDown();
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(KnownMistakes());
        var quizId = Guid.NewGuid();
        _offline.Quizzes.CreateReviewAsync(_examId, _topic1.Id, 10, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(quizId, _examId, _topic1.Id, "Review", DateTimeOffset.UtcNow, null, 0, 0, []));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.MistakesOnly = true;

        await sut.StartTopicQuizCommand.ExecuteAsync(sut.Topics[0]);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>?>(q => (Guid)q![QueryKeys.QuizId] == quizId && (string)q[QueryKeys.QuizTitle] == "Repaso: Tema 1. A"));
    }

    [Fact]
    public async Task StartRandomQuizCommand_ReviewCreationFailsForConnectivity_FallsBackToTheLocalReview()
    {
        GivenApiUp(KnownMistakes());
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var quizId = Guid.NewGuid();
        _offline.Quizzes.CreateReviewAsync(_examId, null, 10, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(quizId, _examId, null, "Review", DateTimeOffset.UtcNow, null, 0, 0, []));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.MistakesOnly = true;

        await sut.StartRandomQuizCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>?>(q => (Guid)q![QueryKeys.QuizId] == quizId));
        sut.ShowOfflineBanner.ShouldBeTrue();
    }

    [Fact]
    public async Task StartRandomQuizCommand_OfflineReviewFails_ShowsTheServiceMessage()
    {
        GivenApiDown();
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(KnownMistakes());
        _offline.Quizzes.CreateReviewAsync(_examId, null, 10, Arg.Any<CancellationToken>())
            .ThrowsAsync(new OfflineQuizException(OfflineQuizException.MistakesNeedConnection));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.MistakesOnly = true;

        await sut.StartRandomQuizCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(OfflineQuizException.MistakesNeedConnection);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }
}

public sealed class QuizOfflineMistakesViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly Guid _quizId = Guid.NewGuid();

    private readonly Guid _examId = Guid.NewGuid();

    private QuizViewModel CreateSut()
    {
        var sut = new QuizViewModel(
            _api,
            Substitute.For<INavigationService>(),
            Substitute.For<IDialogService>(),
            Substitute.For<IScreenReaderAnnouncer>(),
            ReminderTestSupport.CreateService(),
ReminderTestSupport.CreateWidget(),
            _offline.Quizzes,
            _offline.Synchronizer,
            _offline.State,
            Substitute.For<IExternalLinkOpener>(),
            new FakeAppLifecycle(), TimeProvider.System, Substitute.For<IPracticalCaseClockStore>(), Substitute.For<IQuestionNoteStore>(), NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId, [QueryKeys.QuizTitle] = "Repaso de falladas" });
        return sut;
    }

    private static QuizQuestionResponse Question(int order, bool answered = false)
    {
        var options = Enumerable.Range(1, 3).Select(i => new QuizOptionResponse(Guid.NewGuid(), i, $"Option {i}")).ToList();
        AnswerFeedback? feedback = answered ? new AnswerFeedback(options[0].Id, true, options[0].Id, "Explanation", "Art. 1 CE", null) : null;
        return new QuizQuestionResponse(Guid.NewGuid(), order, $"Statement {order}", options, feedback, false, null);
    }

    private void GivenQuiz(string mode, Guid? topicId, params QuizQuestionResponse[] questions) =>
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(_quizId, _examId, topicId, mode, DateTimeOffset.UtcNow, null, 0, 0, questions));

    private void GivenOnlineAnswer(QuizQuestionResponse question, bool correct) =>
        _api.SubmitAnswerAsync(_quizId, Arg.Is<SubmitAnswerRequest>(r => r.QuestionId == question.QuestionId), Arg.Any<CancellationToken>())
            .Returns(new AnswerFeedbackResponse(
                question.QuestionId,
                new AnswerFeedback(question.Options[correct ? 0 : 1].Id, correct, question.Options[0].Id, "Explanation", "Art. 1 CE", null),
                false,
                correct ? 1 : 0,
                correct ? 0 : 1,
                1,
                2,
                new DailyProgressResponse(1, 10, false, 0),
                new XpGainResponse(10, 0, 10, 1, false)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnswerCommand_Online_RecordsTheAnswerInTheMistakesCopy(bool correct)
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenOnlineAnswer(question, correct);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[correct ? 0 : 1]);

        await _offline.Quizzes.Received(1).RecordAnswerAsync(_examId, question.QuestionId, correct, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnswerCommand_RecordingFails_DoesNotBreakTheQuiz()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenOnlineAnswer(question, correct: true);
        _offline.Quizzes.RecordAnswerAsync(_examId, question.QuestionId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("disk"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);

        sut.HasError.ShouldBeFalse();
        sut.IsOffline.ShouldBeFalse();
        sut.HasXpText.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_OfflineFinishedReview_ShowsMistakesLeftFromTheCopy()
    {
        _offline.Network.HasInternet.Returns(false);
        var topicId = Guid.NewGuid();
        GivenQuiz("Review", topicId, Question(1, answered: true));
        _offline.Quizzes.GetAsync(_quizId, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(_quizId, _examId, topicId, "Review", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1, 0, [Question(1, answered: true)]));
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>())
            .Returns(new MistakeSummaryResponse(5, [new TopicMistakeCountResponse(topicId, 2, [Guid.NewGuid(), Guid.NewGuid()]), new TopicMistakeCountResponse(Guid.NewGuid(), 3, [])]));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MistakesLeftText.ShouldBe("Te quedan 2 preguntas falladas");
        sut.AnotherQuizText.ShouldBe("Seguir repasando");
        await _api.DidNotReceiveWithAnyArgs().GetMistakesAsync(default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task OnAppearingAsync_OfflineFinishedReviewWithoutCopy_OmitsTheLine()
    {
        _offline.Network.HasInternet.Returns(false);
        GivenQuiz("Review", null, Question(1, answered: true));
        _offline.Quizzes.GetAsync(_quizId, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(_quizId, _examId, null, "Review", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1, 0, [Question(1, answered: true)]));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.HasMistakesLeftText.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_OnlineFinishedReviewFailsForConnectivity_UsesTheCopy()
    {
        GivenQuiz("Review", null, Question(1, answered: true));
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Quizzes.GetKnownMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(new MistakeSummaryResponse(1, [new TopicMistakeCountResponse(Guid.NewGuid(), 1, [Guid.NewGuid()])]));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.MistakesLeftText.ShouldBe("Te queda 1 pregunta fallada");
    }
}