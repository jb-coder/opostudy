using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

/// <summary>The time of the whole test of a practical case (spec 0072).</summary>
public sealed class PracticalCaseQuizClockViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly FakeClockStore _clocks = new();

    private readonly FakeAppLifecycle _lifecycle = new();

    private readonly OfflineDoubles _offline = new();

    private readonly FakeReminderStore _reminderStore = new();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    private readonly Guid _quizId = Guid.NewGuid();

    private readonly Guid _examId = Guid.NewGuid();

    private QuizViewModel CreateSut()
    {
        var sut = new QuizViewModel(
            _api, Substitute.For<INavigationService>(), Substitute.For<IDialogService>(), _announcer, ReminderTestSupport.CreateService(_reminderStore),
ReminderTestSupport.CreateWidget(),
            _offline.Quizzes, _offline.Synchronizer, _offline.State, Substitute.For<IExternalLinkOpener>(), _lifecycle, _time, _clocks,
            Substitute.For<IQuestionNoteStore>(), NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId, [QueryKeys.QuizTitle] = "Supuesto padrón" });
        return sut;
    }

    private static QuizQuestionResponse Question(int order, bool answered = false)
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        AnswerFeedback? feedback = answered ? new AnswerFeedback(ids[0], true, ids[0], "Explanation", "Art. 1", null) : null;
        return new QuizQuestionResponse(
            Guid.NewGuid(), order, $"Statement {order}", [.. ids.Select((id, i) => new QuizOptionResponse(id, i + 1, $"Option {i + 1}"))], feedback, false, null);
    }

    private QuizResponse CaseQuiz(int estimatedMinutes, DateTimeOffset? finishedAt, params QuizQuestionResponse[] questions) =>
        new(
            _quizId, _examId, null, QuizTitles.PracticalCaseMode, DateTimeOffset.UtcNow, finishedAt, 0, 0, questions,
            new QuizPracticalCaseResponse(Guid.NewGuid(), "Supuesto padrón", "Enunciado", estimatedMinutes));

    private void GivenAnswer(QuizQuestionResponse question, bool finished)
    {
        var selected = question.Options[0].Id;
        _api.SubmitAnswerAsync(_quizId, Arg.Is<SubmitAnswerRequest>(r => r.QuestionId == question.QuestionId), Arg.Any<CancellationToken>())
            .Returns(new AnswerFeedbackResponse(
                question.QuestionId,
                new AnswerFeedback(selected, true, selected, "Explanation", "PostgreSQL 17, 7.2", null),
                finished,
                1,
                0,
                1,
                1,
                new DailyProgressResponse(1, 10, false, 0),
                new XpGainResponse(10, 0, 10, 1, false)));
    }

    [Fact]
    public async Task OnAppearingAsync_PracticalCaseWithMinutes_ShowsTheCardAndRestoresTheTime()
    {
        _clocks.Clocks[_quizId] = new PracticalCaseClock(600, true, DateTimeOffset.UtcNow);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, null, Question(0)));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Clock.IsAvailable.ShouldBeTrue();
        sut.Clock.IsCountdownEnabled.ShouldBeTrue();
        sut.Clock.ClockText.ShouldBe("50:00");
    }

    [Fact]
    public async Task OnAppearingAsync_NotAPracticalCase_HasNoClock()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(new QuizResponse(
            _quizId, _examId, Guid.NewGuid(), "Practice", DateTimeOffset.UtcNow, null, 0, 0, [Question(0)]));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Clock.IsAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_PracticalCaseWithoutMinutes_HasNoClock()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(0, null, Question(0)));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Clock.IsAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task Clock_MeasuresTheWholeTestNotJustOneQuestion()
    {
        var q1 = Question(0);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, null, q1, Question(1)));
        GivenAnswer(q1, finished: false);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _time.Advance(TimeSpan.FromSeconds(40));

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);
        await sut.NextCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(20));

        sut.Clock.ElapsedSeconds.ShouldBe(60);
    }

    [Fact]
    public async Task OnDisappearing_PausesAndSavesTheClock_AndAppStopPausesToo()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, null, Question(0)));
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        _lifecycle.Stop();
        _time.Advance(TimeSpan.FromMinutes(5));
        sut.Clock.ElapsedSeconds.ShouldBe(30);
        _lifecycle.Resume();
        _time.Advance(TimeSpan.FromSeconds(30));
        sut.OnDisappearing();
        _time.Advance(TimeSpan.FromMinutes(5));

        sut.Clock.ElapsedSeconds.ShouldBe(60);
        _clocks.Clocks[_quizId].ElapsedSeconds.ShouldBe(60);
    }

    private async Task<QuizViewModel> LoadedAsync()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        return sut;
    }

    [Fact]
    public async Task NextCommand_LastAnswer_ShowsTheTimeSpentAndDeletesTheClock()
    {
        var q1 = Question(0);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, null, q1));
        GivenAnswer(q1, finished: true);
        _clocks.CountdownDefault = true;
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromMinutes(48));
        sut.OnDisappearing();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);
        await sut.NextCommand.ExecuteAsync(null);

        sut.IsFinished.ShouldBeTrue();
        sut.TimeSpentText.ShouldBe("Tiempo empleado: 48 min de 60 min");
        sut.HasTimeSpent.ShouldBeTrue();
        sut.Clock.IsAvailable.ShouldBeFalse();
        _clocks.Clocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task NextCommand_FinishingOvertime_ShowsTheTimeOver()
    {
        var q1 = Question(0);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, null, q1));
        GivenAnswer(q1, finished: true);
        var sut = await LoadedAsync();
        _time.Advance(TimeSpan.FromMinutes(72));

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);
        await sut.NextCommand.ExecuteAsync(null);

        sut.TimeSpentText.ShouldBe("Tiempo empleado: 1 h 12 min de 60 min (12 min de más)");
    }

    [Fact]
    public async Task OnAppearingAsync_AlreadyFinishedQuiz_ShowsNoTime()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(60, DateTimeOffset.UtcNow, Question(0, answered: true)));
        _clocks.Clocks[_quizId] = new PracticalCaseClock(600, true, DateTimeOffset.UtcNow);

        var sut = await LoadedAsync();

        sut.IsFinished.ShouldBeTrue();
        sut.HasTimeSpent.ShouldBeFalse();
        sut.Clock.IsAvailable.ShouldBeFalse();
    }
}
