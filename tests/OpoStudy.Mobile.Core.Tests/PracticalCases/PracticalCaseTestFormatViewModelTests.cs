using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

/// <summary>The list of practical cases and the quiz screen with the cases of test format (spec 0038).</summary>
public sealed class PracticalCaseTestFormatViewModelTests
{
    private const string Statement = "Tablas del padrón\nCREATE TABLE persona (...);";

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly OfflineDoubles _offline = new();

    private readonly FakeReminderStore _reminderStore = new();

    private readonly Guid _examId = Guid.NewGuid();

    private readonly Guid _quizId = Guid.NewGuid();

    private PracticalCasesViewModel CreateListSut()
    {
        _api.GetGradingQuotaAsync(Arg.Any<CancellationToken>()).Returns(PracticalCaseTestData.Quota());
        _api.GetGradingsAsync(0, 1, Arg.Any<CancellationToken>()).Returns(Array.Empty<GradingSummaryResponse>());
        var sut = new PracticalCasesViewModel(_api, _navigation, new FakeDraftStore(), _offline.State, Substitute.For<IScreenReaderAnnouncer>(), NullLogger<PracticalCasesViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private QuizViewModel CreateQuizSut()
    {
        var sut = new QuizViewModel(_api, _navigation, _dialogs, Substitute.For<IScreenReaderAnnouncer>(), ReminderTestSupport.CreateService(_reminderStore), ReminderTestSupport.CreateWidget(), _offline.Quizzes, _offline.Synchronizer, _offline.State, Substitute.For<IExternalLinkOpener>(), new FakeAppLifecycle(), TimeProvider.System, Substitute.For<IPracticalCaseClockStore>(), Substitute.For<IQuestionNoteStore>(), NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId, [QueryKeys.QuizTitle] = "Supuesto padrón" });
        return sut;
    }

    private static PracticalCaseSummaryResponse TestSummary(int questions = 10, int minutes = 30) =>
        new(Guid.NewGuid(), "Supuesto padrón", "Bloque II-A", 0, 0, minutes, PracticalCaseFormats.Test, questions);

    private static QuizQuestionResponse Question(int order, AnswerFeedback? feedback = null)
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        return new QuizQuestionResponse(
            Guid.NewGuid(),
            order,
            $"Statement {order}",
            [.. ids.Select((id, i) => new QuizOptionResponse(id, i + 1, $"Option {i + 1}"))],
            feedback,
            false,
            null);
    }

    private QuizResponse CaseQuiz(params QuizQuestionResponse[] questions) =>
        new(
            _quizId,
            _examId,
            null,
            QuizTitles.PracticalCaseMode,
            DateTimeOffset.UtcNow,
            null,
            0,
            0,
            questions,
            new QuizPracticalCaseResponse(Guid.NewGuid(), "Supuesto padrón", Statement));

    private void GivenAnswer(QuizQuestionResponse question, int ok, int ko, int total, bool finished = false)
    {
        var selected = question.Options[0].Id;
        _api.SubmitAnswerAsync(_quizId, Arg.Is<SubmitAnswerRequest>(r => r.QuestionId == question.QuestionId), Arg.Any<CancellationToken>())
            .Returns(new AnswerFeedbackResponse(
                question.QuestionId,
                new AnswerFeedback(selected, true, selected, "Explanation", "PostgreSQL 17, 7.2", null),
                finished,
                ok,
                ko,
                ok + ko,
                total,
                new DailyProgressResponse(1, 10, false, 0),
                new XpGainResponse(10, 0, 10, 1, false)));
    }

    // ---- List ----

    [Fact]
    public async Task OpenCaseCommand_TestCase_CreatesTheQuizAndNavigatesToIt()
    {
        var summary = TestSummary();
        _api.GetPracticalCasesAsync(_examId, Arg.Any<CancellationToken>()).Returns([summary]);
        _api.CreatePracticalCaseQuizAsync(summary.Id, Arg.Any<CancellationToken>()).Returns(CaseQuiz(Question(0)));
        var sut = CreateListSut();
        await sut.OnAppearingAsync();

        await sut.OpenCaseCommand.ExecuteAsync(sut.Groups[0][0]);

        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.QuizId] == _quizId && (string)q[QueryKeys.QuizTitle] == "Supuesto padrón"));
        sut.HasError.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenCaseCommand_TestCaseCreationFails_ShowsTheErrorAndDoesNotNavigate()
    {
        var summary = TestSummary();
        _api.GetPracticalCasesAsync(_examId, Arg.Any<CancellationToken>()).Returns([summary]);
        _api.CreatePracticalCaseQuizAsync(summary.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateListSut();
        await sut.OnAppearingAsync();

        await sut.OpenCaseCommand.ExecuteAsync(sut.Groups[0][0]);

        sut.ErrorMessage.ShouldBe(ApiErrorMessages.Unreachable);
        await _navigation.DidNotReceive().GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>>());
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenCaseCommand_DevelopedCase_OpensItsPageWithoutCreatingAQuiz()
    {
        var summary = PracticalCaseTestData.Summary("Desarrollo", "Bloque A");
        _api.GetPracticalCasesAsync(_examId, Arg.Any<CancellationToken>()).Returns([summary]);
        var sut = CreateListSut();
        await sut.OnAppearingAsync();

        await sut.OpenCaseCommand.ExecuteAsync(sut.Groups[0][0]);

        await _api.DidNotReceive().CreatePracticalCaseQuizAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.PracticalCase, Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task Details_TestCase_ShowsFormatQuestionsAndMinutes()
    {
        _api.GetPracticalCasesAsync(_examId, Arg.Any<CancellationToken>()).Returns([TestSummary(questions: 10, minutes: 30), PracticalCaseTestData.Summary("Desarrollo", "Bloque A")]);
        var sut = CreateListSut();

        await sut.OnAppearingAsync();

        var items = sut.Groups.SelectMany(g => g).ToList();
        items.Single(i => i.IsTest).Details.ShouldBe("Tipo test · 10 preguntas · ~30 min");
        items.Single(i => !i.IsTest).Details.ShouldContain("apartados");
    }

    [Fact]
    public void TestCaseDetails_OneQuestion_UsesTheSingular() =>
        PracticalCaseTexts.TestCaseDetails(1, 20).ShouldBe("Tipo test · 1 pregunta · ~20 min");

    // ---- Quiz ----

    [Fact]
    public async Task OnAppearingAsync_PracticalCaseQuiz_ShowsTheStatementExpandedAndHidesBookmark()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(Question(0), Question(1)));
        var sut = CreateQuizSut();

        await sut.OnAppearingAsync();

        sut.IsPracticalCase.ShouldBeTrue();
        sut.CanBookmark.ShouldBeFalse();
        sut.ShowQuestionActions.ShouldBeTrue();
        sut.ShowReportOnly.ShouldBeTrue();
        var block = sut.CaseStatement.ShouldNotBeNull();
        block.Content.ShouldBe(Statement);
        block.Title.ShouldBe("Enunciado del supuesto");
        block.IsExpanded.ShouldBeTrue();
        block.StateText.ShouldBe("Enunciado del supuesto, desplegado");
    }

    [Fact]
    public async Task AnswerCommand_FirstAnswer_CollapsesTheStatementAndTheUserCanReopenIt()
    {
        var q1 = Question(0);
        var q2 = Question(1);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(q1, q2));
        GivenAnswer(q1, 1, 0, 2);
        var sut = CreateQuizSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);

        var block = sut.CaseStatement.ShouldNotBeNull();
        block.IsExpanded.ShouldBeFalse();
        block.StateText.ShouldBe("Enunciado del supuesto, plegado");
        block.ToggleCommand.Execute(null);
        block.IsExpanded.ShouldBeTrue();
    }

    [Fact]
    public async Task AnswerCommand_SecondAnswer_KeepsWhatTheUserChose()
    {
        var q1 = Question(0);
        var q2 = Question(1);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(q1, q2));
        GivenAnswer(q1, 1, 0, 2);
        GivenAnswer(q2, 2, 0, 2, finished: true);
        var sut = CreateQuizSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);
        sut.CaseStatement!.ToggleCommand.Execute(null);
        await sut.NextCommand.ExecuteAsync(null);

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);

        sut.CaseStatement.IsExpanded.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_ResumedPracticalCaseQuizWithAnswers_StartsCollapsed()
    {
        var done = Question(0, new AnswerFeedback(Guid.NewGuid(), false, Guid.NewGuid(), "Explanation", "Art. 1", null));
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(done, Question(1)));
        var sut = CreateQuizSut();

        await sut.OnAppearingAsync();

        sut.CaseStatement.ShouldNotBeNull().IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public async Task AnswerCommand_PracticalCaseQuiz_DoesNotUpdateTheLocalMistakes()
    {
        var q1 = Question(0);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(q1));
        GivenAnswer(q1, 1, 0, 1, finished: true);
        var sut = CreateQuizSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);

        await _offline.Quizzes.DidNotReceive().RecordAnswerAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnswerCommand_ConnectivityErrorInPracticalCaseQuiz_ShowsTheErrorWithoutAdoptingItLocally()
    {
        var q1 = Question(0);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(q1, Question(1)));
        _api.SubmitAnswerAsync(_quizId, Arg.Any<SubmitAnswerRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        var sut = CreateQuizSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[0]);

        sut.ErrorMessage.ShouldBe(ApiErrorMessages.Unreachable);
        sut.IsOffline.ShouldBeFalse();
        sut.IsAnswered.ShouldBeFalse();
        await _offline.Quizzes.DidNotReceive().AdoptAsync(Arg.Any<QuizResponse>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _offline.Quizzes.DidNotReceive().AnswerAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<CancellationToken>());
        sut.CaseStatement!.IsExpanded.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_QuizWithoutCase_HasNoStatementAndCanBookmark()
    {
        var plain = new QuizResponse(_quizId, _examId, null, "Random", DateTimeOffset.UtcNow, null, 0, 0, [Question(0)]);
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(plain);
        var sut = CreateQuizSut();

        await sut.OnAppearingAsync();

        sut.IsPracticalCase.ShouldBeFalse();
        sut.CaseStatement.ShouldBeNull();
        sut.CanBookmark.ShouldBeTrue();
        sut.ShowReportOnly.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_ResumedQuizWithoutTitle_UsesTheTitleOfTheCase()
    {
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>()).Returns(CaseQuiz(Question(0)));
        var sut = new QuizViewModel(_api, _navigation, _dialogs, Substitute.For<IScreenReaderAnnouncer>(), ReminderTestSupport.CreateService(_reminderStore), ReminderTestSupport.CreateWidget(), _offline.Quizzes, _offline.Synchronizer, _offline.State, Substitute.For<IExternalLinkOpener>(), new FakeAppLifecycle(), TimeProvider.System, Substitute.For<IPracticalCaseClockStore>(), Substitute.For<IQuestionNoteStore>(), NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId });

        await sut.OnAppearingAsync();

        sut.QuizTitle.ShouldBe("Supuesto padrón");
    }

    // ---- Titles ----

    [Fact]
    public void For_PracticalCaseSummary_ReturnsTheCaseTitle()
    {
        var summary = new QuizSummaryResponse(Guid.NewGuid(), _examId, null, null, QuizTitles.PracticalCaseMode, DateTimeOffset.UtcNow, null, 10, 3, 1, "Supuesto padrón");

        QuizTitles.For(summary).ShouldBe("Supuesto padrón");
    }
}
