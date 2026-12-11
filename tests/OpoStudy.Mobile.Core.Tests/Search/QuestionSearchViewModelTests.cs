using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Search;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Search;

public sealed class QuestionSearchViewModelTests
{
    private static readonly DateTimeOffset At = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly Guid _examId = Guid.NewGuid();
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IQuestionSearchService _search = Substitute.For<IQuestionSearchService>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static QuestionSearchResultResponse Result(int topicNumber, string statement, Guid? topicId = null) =>
        new(
            Guid.NewGuid(),
            topicId ?? new Guid(topicNumber, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]),
            topicNumber,
            $"Título {topicNumber}",
            statement,
            [new QuestionSearchOptionResponse(Guid.NewGuid(), "Falsa", false), new QuestionSearchOptionResponse(Guid.NewGuid(), "Cierta", true)],
            "Aclaración",
            null,
            null);

    private static QuizResponse QuizOf(Guid id) => new(id, Guid.NewGuid(), null, "Search", At, null, 0, 0, []);

    private QuestionSearchViewModel CreateSut()
    {
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, string>());
        var sut = new QuestionSearchViewModel(
            _navigation,
            _search,
            _notes,
            _api,
            _offline.Quizzes,
            _offline.State,
            _announcer,
            NullLogger<QuestionSearchViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private void GivenResults(bool isOffline = false, bool hasMore = false, params QuestionSearchResultResponse[] results) =>
        _search.SearchAsync(_examId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new QuestionSearchResult(new QuestionSearchResponse(results, hasMore), isOffline));

    private static async Task SearchAsync(QuestionSearchViewModel sut, string text)
    {
        sut.SearchText = text;
        await sut.SearchCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task OnAppearingAsync_Initially_ShowsTheHelpAndNothingElse()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowHelp.ShouldBeTrue();
        sut.ShowNoResults.ShouldBeFalse();
        sut.HasResults.ShouldBeFalse();
        sut.HasError.ShouldBeFalse();
        sut.IsSearching.ShouldBeFalse();
        QuestionSearchViewModel.HelpText.ShouldBe("Busca en los enunciados, las respuestas, las aclaraciones y tus notas.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("  a  ")]
    public async Task SearchCommand_ShorterThanTwoCharacters_DoesNotSearchAndShowsTheMessage(string text)
    {
        var sut = CreateSut();

        await SearchAsync(sut, text);

        await _search.DidNotReceiveWithAnyArgs().SearchAsync(default, default!, Ct);
        sut.ErrorMessage.ShouldBe("Escribe al menos 2 caracteres.");
        sut.ShowHelp.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_WithResults_GroupsByTopicNumberKeepingTheRelevanceOrderInside()
    {
        var a = Result(5, "A");
        var b = Result(2, "B");
        var c = Result(5, "C");
        var d = Result(2, "D");
        GivenResults(results: [a, b, c, d]);
        var sut = CreateSut();

        await SearchAsync(sut, "  silencio ");

        await _search.Received(1).SearchAsync(_examId, "silencio", Arg.Any<CancellationToken>());
        sut.Groups.Select(g => g.Title).ShouldBe(["Tema 2. Título 2", "Tema 5. Título 5"]);
        sut.Groups[0].Select(i => i.Statement).ShouldBe(["B", "D"]);
        sut.Groups[1].Select(i => i.Statement).ShouldBe(["A", "C"]);
        sut.Groups[0].CountText.ShouldBe("2 preguntas");
        sut.CountText.ShouldBe("4 preguntas");
        sut.HasResults.ShouldBeTrue();
        sut.HasSearched.ShouldBeTrue();
        sut.ShowHelp.ShouldBeFalse();
        sut.ShowNoResults.ShouldBeFalse();
        sut.IsSearching.ShouldBeFalse();
        sut.HasMore.ShouldBeFalse();
        sut.IsOfflineResult.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_NoResults_ShowsTheEmptyStateWithTheText()
    {
        GivenResults();
        var sut = CreateSut();

        await SearchAsync(sut, "xyz");

        sut.ShowNoResults.ShouldBeTrue();
        sut.NoResultsText.ShouldBe("No hay preguntas con «xyz».");
        sut.HasResults.ShouldBeFalse();
        sut.StartQuizCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_HasMoreAndOfflineResults_RaiseTheirNotices()
    {
        GivenResults(isOffline: true, hasMore: true, Result(1, "A"));
        var sut = CreateSut();

        await SearchAsync(sut, "silencio");

        sut.HasMore.ShouldBeTrue();
        sut.IsOfflineResult.ShouldBeTrue();
        QuestionSearchViewModel.HasMoreText.ShouldBe("Se muestran las 50 más relevantes. Afina la búsqueda para ver otras.");
        QuestionSearchViewModel.OfflineResultsText.ShouldBe("Resultados de la copia sin conexión.");
    }

    [Fact]
    public async Task SearchCommand_ResultWithANote_ShowsYourNote()
    {
        var withNote = Result(1, "A");
        GivenResults(results: [withNote, Result(1, "B")]);
        var sut = CreateSut();
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, string> { [withNote.QuestionId] = "Mi truco" });

        await SearchAsync(sut, "silencio");

        sut.Groups[0][0].HasNote.ShouldBeTrue();
        sut.Groups[0][0].NoteText.ShouldBe("Mi truco");
        sut.Groups[0][1].HasNote.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_ReadingTheNotesFails_StillShowsTheResults()
    {
        GivenResults(results: Result(1, "A"));
        var sut = CreateSut();
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

        await SearchAsync(sut, "silencio");

        sut.HasResults.ShouldBeTrue();
        sut.Groups[0][0].HasNote.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_ServiceThrowsNoCopy_ShowsItsMessage()
    {
        _search.SearchAsync(_examId, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new QuestionSearchException());
        var sut = CreateSut();

        await SearchAsync(sut, "silencio");

        sut.ErrorMessage.ShouldBe("Sin conexión y sin copia descargada de esta oposición.");
        sut.HasResults.ShouldBeFalse();
        sut.ShowHelp.ShouldBeFalse();
        sut.ShowNoResults.ShouldBeFalse();
        sut.IsSearching.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_UnexpectedFailure_ShowsAGenericError()
    {
        _search.SearchAsync(_examId, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await SearchAsync(sut, "silencio");

        sut.HasError.ShouldBeTrue();
        sut.IsSearching.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_WhileSearching_ShowsTheSpinner()
    {
        var gate = new TaskCompletionSource<QuestionSearchResult>();
        _search.SearchAsync(_examId, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = CreateSut();
        sut.SearchText = "silencio";

        var running = sut.SearchCommand.ExecuteAsync(null);

        sut.IsSearching.ShouldBeTrue();
        sut.ShowHelp.ShouldBeFalse();
        gate.SetResult(new QuestionSearchResult(new QuestionSearchResponse([Result(1, "A")], false), false));
        await running;
        sut.IsSearching.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchCommand_NewSearchWhileOneRuns_CancelsThePreviousAndKeepsTheNewResults()
    {
        CancellationToken firstToken = default;
        var first = new TaskCompletionSource<QuestionSearchResult>();
        _search.SearchAsync(_examId, "uno", Arg.Do<CancellationToken>(t => firstToken = t)).Returns(first.Task);
        _search.SearchAsync(_examId, "dos", Arg.Any<CancellationToken>())
            .Returns(new QuestionSearchResult(new QuestionSearchResponse([Result(1, "Segunda")], false), false));
        var sut = CreateSut();
        sut.SearchText = "uno";
        var firstRun = sut.SearchCommand.ExecuteAsync(null);

        await SearchAsync(sut, "dos");
        firstToken.IsCancellationRequested.ShouldBeTrue();
        first.SetResult(new QuestionSearchResult(new QuestionSearchResponse([Result(1, "Primera")], false), false));
        await firstRun;

        sut.Groups.Single().Single().Statement.ShouldBe("Segunda");
        sut.IsSearching.ShouldBeFalse();
    }

    [Fact]
    public async Task ToggleItemCommand_ExpandsAndFoldsTheResultAndUpdatesTheDescription()
    {
        GivenResults(results: Result(1, "¿Qué es?"));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");
        var item = sut.Groups[0][0];
        item.IsExpanded.ShouldBeFalse();
        item.Description.ShouldBe("¿Qué es?. plegado");
        item.CollapsedStatementLines.ShouldBe(3);

        sut.ToggleItemCommand.Execute(item);

        item.IsExpanded.ShouldBeTrue();
        item.Description.ShouldBe("¿Qué es?. desplegado");
        item.CollapsedStatementLines.ShouldBe(-1);

        sut.ToggleItemCommand.Execute(item);

        item.IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public async Task Item_Options_MarkTheCorrectOneWithTheWordCorrecta()
    {
        GivenResults(results: Result(1, "A"));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");

        var options = sut.Groups[0][0].Options;

        options.Select(o => o.IsCorrect).ShouldBe([false, true]);
        options[0].Description.ShouldBe("Falsa");
        options[1].Description.ShouldBe("Correcta: Cierta");
        QuestionSearchOptionItem.CorrectText.ShouldBe("Correcta");
    }

    [Fact]
    public async Task StartQuizCommand_Online_AsksTheServerWithTheResultIds()
    {
        var results = new[] { Result(1, "A"), Result(2, "B"), Result(2, "C") };
        GivenResults(results: results);
        var quizId = Guid.NewGuid();
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(QuizOf(quizId));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _api.Received(1).CreateQuizAsync(
            Arg.Is<CreateQuizRequest>(r => r.ExamId == _examId && r.TopicId == null && r.QuestionCount == 3
                && r.QuestionIds != null && r.QuestionIds.SequenceEqual(results.Select(x => x.QuestionId))),
            Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.QuizId] == quizId && (string)p[QueryKeys.QuizTitle] == "Resultados de búsqueda"));
        await _offline.Quizzes.DidNotReceiveWithAnyArgs().CreateSearchAsync(default, default!, Ct);
    }

    [Fact]
    public async Task StartQuizCommand_Offline_BuildsTheQuizLocally()
    {
        var results = new[] { Result(1, "A"), Result(2, "B") };
        GivenResults(isOffline: true, results: results);
        _offline.Network.HasInternet.Returns(false);
        var quizId = Guid.NewGuid();
        _offline.Quizzes.CreateSearchAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(quizId));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _api.DidNotReceiveWithAnyArgs().CreateQuizAsync(default!, Ct);
        await _offline.Quizzes.Received(1).CreateSearchAsync(
            _examId,
            Arg.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(results.Select(x => x.QuestionId))),
            Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(
            Routes.Quiz,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.QuizId] == quizId && (string)p[QueryKeys.QuizTitle] == "Resultados de búsqueda"));
    }

    [Fact]
    public async Task StartQuizCommand_ConnectionDropsCreatingTheQuiz_FallsBackToTheLocalCopy()
    {
        GivenResults(results: Result(1, "A"));
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        _offline.Quizzes.CreateSearchAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(QuizOf(Guid.NewGuid()));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");

        await sut.StartQuizCommand.ExecuteAsync(null);

        await _offline.Quizzes.Received(1).CreateSearchAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>>());
        _offline.State.IsOffline.ShouldBeTrue();
    }

    [Fact]
    public async Task StartQuizCommand_OfflineCopyCannotBuildTheQuiz_ShowsTheMessage()
    {
        GivenResults(isOffline: true, results: Result(1, "A"));
        _offline.Network.HasInternet.Returns(false);
        _offline.Quizzes.CreateSearchAsync(_examId, Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OfflineQuizException(OfflineQuizException.NoQuestionsAvailable));
        var sut = CreateSut();
        await SearchAsync(sut, "silencio");

        await sut.StartQuizCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(OfflineQuizException.NoQuestionsAvailable);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default(IReadOnlyDictionary<string, object>)!);
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OnDisappearing_WhileSearching_CancelsTheSearchAndStopsTheSpinner()
    {
        CancellationToken token = default;
        var gate = new TaskCompletionSource<QuestionSearchResult>();
        _search.SearchAsync(_examId, Arg.Any<string>(), Arg.Do<CancellationToken>(t => token = t)).Returns(gate.Task);
        var sut = CreateSut();
        sut.SearchText = "silencio";
        var running = sut.SearchCommand.ExecuteAsync(null);

        sut.OnDisappearing();
        gate.SetCanceled(token);
        await running;

        token.IsCancellationRequested.ShouldBeTrue();
        sut.IsSearching.ShouldBeFalse();
    }
}
