using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class QuizNotesViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly Guid _quizId = Guid.NewGuid();
    private readonly Guid _examId = Guid.NewGuid();
    private readonly Guid _topicId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private QuizViewModel CreateSut()
    {
        var sut = new QuizViewModel(
            _api,
            _navigation,
            Substitute.For<IDialogService>(),
            Substitute.For<IScreenReaderAnnouncer>(),
            ReminderTestSupport.CreateService(new FakeReminderStore()),
            ReminderTestSupport.CreateWidget(),
            _offline.Quizzes,
            _offline.Synchronizer,
            _offline.State,
            Substitute.For<IExternalLinkOpener>(),
            new FakeAppLifecycle(),
            TimeProvider.System,
            Substitute.For<IPracticalCaseClockStore>(),
            _notes,
            NullLogger<QuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.QuizId] = _quizId, [QueryKeys.QuizTitle] = "Tema 4" });
        return sut;
    }

    private static QuizQuestionResponse Question(int order, bool answered = false)
    {
        var options = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        return new QuizQuestionResponse(
            Guid.NewGuid(),
            order,
            $"Statement {order}",
            [.. options.Select((id, i) => new QuizOptionResponse(id, i + 1, $"Option {i + 1}"))],
            answered ? new AnswerFeedback(options[1], false, options[0], "Explanation", "Art. 1", null) : null,
            false,
            null);
    }

    private void GivenQuiz(string mode, Guid? topicId, params QuizQuestionResponse[] questions) =>
        _api.GetQuizAsync(_quizId, Arg.Any<CancellationToken>())
            .Returns(new QuizResponse(_quizId, _examId, topicId, mode, DateTimeOffset.UtcNow, null, 0, 0, questions));

    private void GivenNotes(params (QuizQuestionResponse Question, string Text)[] notes) =>
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(notes.ToDictionary(n => n.Question.QuestionId, n => n.Text));

    private void GivenAnswerOf(QuizQuestionResponse question) =>
        _api.SubmitAnswerAsync(_quizId, Arg.Any<SubmitAnswerRequest>(), Arg.Any<CancellationToken>())
            .Returns(new AnswerFeedbackResponse(
                question.QuestionId,
                new AnswerFeedback(question.Options[1].Id, false, question.Options[0].Id, "Explanation", "Art. 1", null),
                false,
                0,
                1,
                1,
                2,
                new DailyProgressResponse(1, 10, false, 0),
                new XpGainResponse(0, 0, 0, 1, false)));

    [Fact]
    public async Task NoteSection_BeforeAnswering_ShowsNothingEvenWithANote()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenNotes((question, "Mi truco"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsAnswered.ShouldBeFalse();
        sut.ShowNoteSection.ShouldBeFalse();
        sut.ShowNoteCard.ShouldBeFalse();
    }

    [Fact]
    public async Task NoteSection_AfterAnsweringAQuestionWithNote_ShowsTheCardAndEditButton()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenNotes((question, "Mi truco"));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);

        sut.ShowNoteSection.ShouldBeTrue();
        sut.ShowNoteCard.ShouldBeTrue();
        sut.CurrentNote.ShouldBe("Mi truco");
        sut.NoteButtonText.ShouldBe("Editar nota");
    }

    [Fact]
    public async Task NoteSection_AfterAnsweringAQuestionWithoutNote_OnlyOffersToAddOne()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);

        sut.ShowNoteSection.ShouldBeTrue();
        sut.ShowNoteCard.ShouldBeFalse();
        sut.NoteButtonText.ShouldBe("Añadir nota");
    }

    [Fact]
    public async Task NoteSection_NextQuestion_HidesItAgainUntilAnswered()
    {
        var first = Question(1);
        GivenQuiz("Random", null, first, Question(2));
        GivenNotes((first, "Mi truco"));
        GivenAnswerOf(first);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);

        await sut.NextCommand.ExecuteAsync(null);

        sut.ShowNoteSection.ShouldBeFalse();
        sut.CurrentNote.ShouldBeEmpty();
    }

    [Fact]
    public async Task NoteChanged_ForTheCurrentQuestion_UpdatesTheCard()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);
        _notes.GetAsync(question.QuestionId, Arg.Any<CancellationToken>()).Returns("Nota nueva");

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, question.QuestionId);

        sut.CurrentNote.ShouldBe("Nota nueva");
        sut.ShowNoteCard.ShouldBeTrue();
        sut.NoteButtonText.ShouldBe("Editar nota");
    }

    [Fact]
    public async Task NoteChanged_NoteDeleted_RemovesTheCard()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenNotes((question, "Antes"));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);
        _notes.GetAsync(question.QuestionId, Arg.Any<CancellationToken>()).Returns((string?)null);

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, question.QuestionId);

        sut.ShowNoteCard.ShouldBeFalse();
        sut.NoteButtonText.ShouldBe("Añadir nota");
    }

    [Fact]
    public async Task NoteChanged_AfterLeavingThePage_IsIgnored()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);
        sut.OnDisappearing();
        _notes.GetAsync(question.QuestionId, Arg.Any<CancellationToken>()).Returns("Tarde");

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, question.QuestionId);

        sut.CurrentNote.ShouldBeEmpty();
    }

    [Fact]
    public async Task OnAppearingAsync_BackFromTheEditor_ReadsTheNotesAgain()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);
        GivenNotes((question, "Escrita en el editor"));

        await sut.OnAppearingAsync();

        sut.CurrentNote.ShouldBe("Escrita en el editor");
    }

    [Fact]
    public async Task OnAppearingAsync_NotesCannotBeRead_StillShowsTheQuiz()
    {
        GivenQuiz("Random", null, Question(1));
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsLoaded.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task EditNoteCommand_AnsweredQuestionOfATopicQuiz_OpensTheEditorWithTheDraft()
    {
        var question = Question(1);
        GivenQuiz("ByTopic", _topicId, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);

        await sut.EditNoteCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.NoteEditor,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                p[QueryKeys.NoteDraft].Equals(new QuestionNoteDraft(question.QuestionId, _examId, _topicId, "Tema 4", "Statement 1"))));
    }

    [Fact]
    public async Task EditNoteCommand_RandomQuiz_LeavesTheTopicAndTitleForTheStoreToComplete()
    {
        var question = Question(1);
        GivenQuiz("Random", null, question, Question(2));
        GivenAnswerOf(question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.AnswerCommand.ExecuteAsync(sut.Options[1]);

        await sut.EditNoteCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.NoteEditor,
            Arg.Is<IReadOnlyDictionary<string, object>>(p =>
                p[QueryKeys.NoteDraft].Equals(new QuestionNoteDraft(question.QuestionId, _examId, null, null, "Statement 1"))));
    }

    [Fact]
    public async Task EditNoteCommand_BeforeAnswering_DoesNothing()
    {
        GivenQuiz("Random", null, Question(1), Question(2));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.EditNoteCommand.ExecuteAsync(null);

        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task Summary_ShowsTheNoteOfEveryQuestionThatHasOne()
    {
        var answered = Question(1, answered: true);
        var unanswered = Question(2, answered: true);
        var without = Question(3, answered: true);
        GivenQuiz("Random", null, answered, unanswered, without);
        GivenNotes((answered, "Nota 1"), (unanswered, "Nota 2"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.SummaryItems.Count.ShouldBe(3);
        sut.SummaryItems[0].Note.ShouldBe("Nota 1");
        sut.SummaryItems[0].NoteButtonText.ShouldBe("Editar nota");
        sut.SummaryItems[1].Note.ShouldBe("Nota 2");
        sut.SummaryItems[2].HasNote.ShouldBeFalse();
        sut.SummaryItems[2].NoteButtonText.ShouldBe("Añadir nota");
    }

    [Fact]
    public void SummaryItem_UnansweredQuestionWithNote_StillShowsIt()
    {
        var item = new SummaryItem(1, "Enunciado", false, string.Empty, string.Empty, IsAnswered: false, Note: "Nota");

        item.HasNote.ShouldBeTrue();
        item.NoteButtonText.ShouldBe("Editar nota");
    }

    [Fact]
    public async Task EditSummaryNoteCommand_OpensTheEditorOnThatQuestion()
    {
        var first = Question(1, answered: true);
        var second = Question(2, answered: true);
        GivenQuiz("Random", null, first, second);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.EditSummaryNoteCommand.ExecuteAsync(sut.SummaryItems[1]);

        await _navigation.Received(1).GoToAsync(
            Routes.NoteEditor,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => ((QuestionNoteDraft)p[QueryKeys.NoteDraft]).QuestionId == second.QuestionId));
    }

    [Fact]
    public async Task Summary_NoteChanged_RebuildsTheItemsWithTheNewNote()
    {
        var question = Question(1, answered: true);
        GivenQuiz("Random", null, question);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _notes.GetAsync(question.QuestionId, Arg.Any<CancellationToken>()).Returns("Añadida desde el resumen");

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, question.QuestionId);

        sut.SummaryItems[0].Note.ShouldBe("Añadida desde el resumen");
        sut.SummaryItems[0].HasNote.ShouldBeTrue();
    }
}
