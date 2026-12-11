using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Tests.Offline;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class QuestionNotesViewModelTests
{
    private static readonly DateTimeOffset At = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly IQuestionNoteSync _sync = Substitute.For<IQuestionNoteSync>();
    private readonly Guid _examId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static LocalQuestionNote Note(int n, bool withTopic = true) =>
        new(Guid.NewGuid(), Guid.Empty, withTopic ? Guid.NewGuid() : null, withTopic ? $"Tema {n}" : "Supuesto 1", $"Enunciado {n}", $"Nota {n}", At.AddMinutes(-n));

    private QuestionNotesViewModel CreateSut()
    {
        var sut = new QuestionNotesViewModel(
            _navigation,
            _notes,
            _sync,
            _api,
            _offline.Quizzes,
            _offline.State,
            Substitute.For<IScreenReaderAnnouncer>(),
            NullLogger<QuestionNotesViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private void GivenNotes(params LocalQuestionNote[] notes) =>
        _notes.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns(notes);

    private static QuizResponse QuizOf(Guid id) =>
        new(id, Guid.NewGuid(), null, "Notes", At, null, 0, 0, []);

    [Fact]
    public async Task OnAppearingAsync_WithNotes_ListsThemInOrderWithTheirContext()
    {
        var first = Note(1);
        GivenNotes(first, Note(2));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Notes.Count.ShouldBe(2);
        sut.Notes[0].ContextTitle.ShouldBe("Tema 1");
        sut.Notes[0].Statement.ShouldBe("Enunciado 1");
        sut.Notes[0].DetailText.ShouldBe("Tu nota: Nota 1");
        sut.IsEmpty.ShouldBeFalse();
        sut.CountText.ShouldBe("2 preguntas");
        sut.CanStartQuiz.ShouldBeTrue();
        sut.HasNotesWithoutTopic.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_NoNotes_ShowsTheEmptyStateWithoutTheQuizButton()
    {
        GivenNotes();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.IsEmpty.ShouldBeTrue();
        sut.CanStartQuiz.ShouldBeFalse();
        sut.StartQuizCommand.CanExecute(null).ShouldBeFalse();
        sut.CountText.ShouldBeEmpty();
    }

    [Fact]
    public async Task OnAppearingAsync_OnlyNotesWithoutTopic_HidesTheQuizButtonAndWarns()
    {
        GivenNotes(Note(1, withTopic: false));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.CanStartQuiz.ShouldBeFalse();
        sut.HasNotesWithoutTopic.ShouldBeTrue();
        QuestionNotesViewModel.NotesWithoutTopicText.ShouldBe("Las notas de supuestos y exámenes oficiales no entran en el test.");
    }

    [Fact]
    public async Task OnAppearingAsync_MixedNotes_KeepsTheButtonAndWarnsAboutTheOthers()
    {
        GivenNotes(Note(1), Note(2, withTopic: false));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.CanStartQuiz.ShouldBeTrue();
        sut.HasNotesWithoutTopic.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_ReadsTheNotesOfTheExamFromTheStore()
    {
        GivenNotes();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        await _notes.Received(1).ListAsync(_examId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NoteChanged_WhileTheScreenIsOpen_ReloadsTheList()
    {
        GivenNotes(Note(1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        GivenNotes(Note(1), Note(2));

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, Guid.NewGuid());

        sut.Notes.Count.ShouldBe(2);
    }

    [Fact]
    public async Task NoteChanged_AfterLeavingTheScreen_IsIgnored()
    {
        GivenNotes(Note(1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.OnDisappearing();
        GivenNotes(Note(1), Note(2));

        _notes.Changed += Raise.Event<EventHandler<Guid>>(_notes, Guid.NewGuid());

        sut.Notes.Count.ShouldBe(1);
    }

    [Fact]
    public async Task OpenNoteCommand_OpensTheEditorWithTheDraftOfThatNote()
    {
        var note = Note(1);
        GivenNotes(note);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OpenNoteCommand.ExecuteAsync(sut.Notes[0]);

        await _navigation.Received(1).GoToAsync(
            Routes.NoteEditor,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => p[QueryKeys.NoteDraft].Equals(note.ToDraft())));
    }

    [Fact]
    public async Task StartQuizCommand_Online_SendsThePendingNotesAndThenAsksTheServer()
    {
        GivenNotes(Note(1), Note(2), Note(3, withTopic: false));
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns(false);
        var quizId = Guid.NewGuid();
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(QuizOf(quizId));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        Received.InOrder(() =>
        {
            _sync.FlushAsync(Arg.Any<CancellationToken>());
            _api.CreateQuizAsync(Arg.Is<CreateQuizRequest>(r => r.ExamId == _examId && r.TopicId == null && r.QuestionCount == 2 && r.NotedOnly && !r.BookmarkedOnly), Arg.Any<CancellationToken>());
        });
        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.QuizId] == quizId && (string)p[QueryKeys.QuizTitle] == "Preguntas con nota"));
        await _offline.Quizzes.DidNotReceiveWithAnyArgs().CreateNotesAsync(default, default!, Ct);
    }

    [Fact]
    public async Task StartQuizCommand_MoreNotesThanTheMaximum_AsksForAtMost100Questions()
    {
        GivenNotes([.. Enumerable.Range(1, 120).Select(n => Note(n))]);
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns(false);
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(QuizOf(Guid.NewGuid()));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _api.Received(1).CreateQuizAsync(Arg.Is<CreateQuizRequest>(r => r.QuestionCount == 100), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartQuizCommand_NotesStillPending_BuildsTheQuizLocallyWithoutCallingTheServer()
    {
        var withTopic = Note(1);
        GivenNotes(withTopic, Note(2, withTopic: false));
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns(true);
        var quizId = Guid.NewGuid();
        _offline.Quizzes.CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(quizId));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _api.DidNotReceiveWithAnyArgs().CreateQuizAsync(default!, Ct);
        await _offline.Quizzes.Received(1).CreateNotesAsync(_examId, Arg.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { withTopic.QuestionId })), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.QuizId] == quizId));
    }

    [Fact]
    public async Task StartQuizCommand_SendingTheNotesFails_BuildsTheQuizLocally()
    {
        GivenNotes(Note(1));
        _sync.FlushAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        _offline.Quizzes.CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(Guid.NewGuid()));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _api.DidNotReceiveWithAnyArgs().CreateQuizAsync(default!, Ct);
        await _offline.Quizzes.Received(1).CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartQuizCommand_Offline_BuildsTheQuizLocallyWithoutSendingAnything()
    {
        GivenNotes(Note(1));
        _offline.Network.HasInternet.Returns(false);
        _offline.Quizzes.CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(Guid.NewGuid()));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _sync.DidNotReceiveWithAnyArgs().FlushAsync(Ct);
        await _api.DidNotReceiveWithAnyArgs().CreateQuizAsync(default!, Ct);
        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task StartQuizCommand_ConnectionDropsCreatingTheQuiz_FallsBackToTheLocalCopy()
    {
        GivenNotes(Note(1));
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns(false);
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("no route"));
        _offline.Quizzes.CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(Guid.NewGuid()));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _offline.Quizzes.Received(1).CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>>());
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task StartQuizCommand_ServerAnswers422_ShowsTheErrorAndDoesNotNavigate()
    {
        GivenNotes(Note(1));
        _sync.FlushAsync(Arg.Any<CancellationToken>()).Returns(false);
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await OfflineTestData.ApiExceptionAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_notes"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        sut.HasError.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
        await _offline.Quizzes.DidNotReceiveWithAnyArgs().CreateNotesAsync(default, default!, Ct);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task StartQuizCommand_LocalCopyHasNoneOfTheQuestions_ShowsTheNoNotesMessage()
    {
        GivenNotes(Note(1));
        _offline.Network.HasInternet.Returns(false);
        _offline.Quizzes.CreateNotesAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OfflineQuizException(OfflineQuizException.NoNotesAvailable));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.StartQuizCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe("No tienes preguntas con nota aquí.");
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }
}
