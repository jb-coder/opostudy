using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Progress;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Flashcards;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class FlashcardsViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly OfflineDoubles _offline = new();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly IExternalLinkOpener _linkOpener = Substitute.For<IExternalLinkOpener>();

    private readonly Guid _examId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private FlashcardsViewModel CreateSut(FlashcardSource source = FlashcardSource.All, Guid? topicId = null, int count = 20)
    {
        var sut = new FlashcardsViewModel(
            _api,
            _navigation,
            _dialogs,
            Substitute.For<IScreenReaderAnnouncer>(),
            ReminderTestSupport.CreateService(new FakeReminderStore()),
            _offline.State,
            _linkOpener,
            Substitute.For<IQuestionNoteStore>(),
            NullLogger<FlashcardsViewModel>.Instance);
        var query = new Dictionary<string, object>
        {
            [QueryKeys.ExamId] = _examId,
            [QueryKeys.FlashcardSource] = source,
            [QueryKeys.FlashcardCount] = count,
            [QueryKeys.QuizTitle] = "Tarjetas: todo el temario",
        };
        if (topicId is { } id)
        {
            query[QueryKeys.TopicId] = id;
        }

        sut.ApplyQuery(query);
        return sut;
    }

    private static FlashcardResponse Card(int number, string? explanation = "Explicación", string? sourceUrl = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Tema 1", $"Enunciado {number}", $"Respuesta {number}", explanation, "art. 1", sourceUrl);

    private void GivenDeck(int excluded = 0, params FlashcardResponse[] cards) =>
        _api.GetFlashcardsAsync(_examId, Arg.Any<FlashcardSource>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new FlashcardDeckResponse(cards, excluded));

    private void GivenRating(bool goalMetNow = false, int answeredToday = 1) =>
        _api.ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>())
            .Returns(new FlashcardReviewResponse(
                new DailyProgressResponse(answeredToday, 10, goalMetNow, 3),
                new XpGainResponse(2, 0, 100, 1, false)));

    private static async Task<ApiException> ProblemAsync(HttpStatusCode status, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/v1/flashcards/reviews");
        using var response = new HttpResponseMessage(status) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/problem+json") };
        return await ApiException.Create(request, HttpMethod.Post, response, new RefitSettings());
    }

    [Fact]
    public async Task OnAppearingAsync_Deck_ShowsFirstCardFront()
    {
        var topicId = Guid.NewGuid();
        GivenDeck(0, Card(1), Card(2));
        var sut = CreateSut(FlashcardSource.Bookmarked, topicId, 15);

        await sut.OnAppearingAsync();

        await _api.Received(1).GetFlashcardsAsync(_examId, FlashcardSource.Bookmarked, topicId, 15, Arg.Any<CancellationToken>());
        sut.ShowCard.ShouldBeTrue();
        sut.ShowEmpty.ShouldBeFalse();
        sut.Title.ShouldBe("Tarjetas: todo el temario");
        sut.ProgressText.ShouldBe("Tarjeta 1 de 2");
        sut.TopicName.ShouldBe("Tema 1");
        sut.Statement.ShouldBe("Enunciado 1");
        sut.IsAnswerShown.ShouldBeFalse();
        sut.IsAnswerHidden.ShouldBeTrue();
        sut.ShowAnswerCommand.CanExecute(null).ShouldBeTrue();
        sut.RateCommand.CanExecute(true).ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_EmptyDeck_ShowsEmptyTextWithoutExcluded()
    {
        GivenDeck();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowEmpty.ShouldBeTrue();
        sut.ShowCard.ShouldBeFalse();
        sut.EmptyText.ShouldBe("No hay tarjetas para repasar aquí.");
    }

    [Theory]
    [InlineData(1, "No hay tarjetas para repasar aquí. 1 pregunta de este filtro no sirve como tarjeta porque depende de las opciones.")]
    [InlineData(3, "No hay tarjetas para repasar aquí. 3 preguntas de este filtro no sirven como tarjeta porque dependen de las opciones.")]
    public async Task OnAppearingAsync_EmptyDeckWithExcluded_AddsTheExcludedLine(int excluded, string expected)
    {
        GivenDeck(excluded);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowEmpty.ShouldBeTrue();
        sut.EmptyText.ShouldBe(expected);
    }

    [Fact]
    public async Task OnAppearingAsync_ConnectivityError_ShowsNeedsConnectionAndAllowsRetry()
    {
        _api.GetFlashcardsAsync(_examId, Arg.Any<FlashcardSource>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("down"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ErrorMessage.ShouldBe("El modo tarjeta necesita conexión.");
        sut.ShowLoadError.ShouldBeTrue();
        sut.ShowCard.ShouldBeFalse();
        sut.LoadCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_ServerError_ShowsApiMessage()
    {
        _api.GetFlashcardsAsync(_examId, Arg.Any<FlashcardSource>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync(HttpStatusCode.InternalServerError, "{}"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ErrorMessage.ShouldBe(ApiErrorMessages.ServerError);
        sut.ShowLoadError.ShouldBeTrue();
    }

    [Fact]
    public async Task OnAppearingAsync_AlreadyLoaded_DoesNotReloadTheDeck()
    {
        GivenDeck(0, Card(1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OnAppearingAsync();

        await _api.Received(1).GetFlashcardsAsync(_examId, Arg.Any<FlashcardSource>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowAnswerCommand_Executed_ShowsBackWithAnswerAndDetails()
    {
        GivenDeck(0, Card(1, sourceUrl: "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ShowAnswerCommand.Execute(null);

        sut.IsAnswerShown.ShouldBeTrue();
        sut.IsAnswerHidden.ShouldBeFalse();
        sut.Statement.ShouldBe("Enunciado 1");
        sut.Answer.ShouldBe("Respuesta 1");
        sut.Explanation.ShouldBe("Explicación");
        sut.HasExplanation.ShouldBeTrue();
        sut.LegalReferenceText.ShouldBe("Fuente: art. 1");
        sut.HasSourceUrl.ShouldBeTrue();
        sut.SourceLinkText.ShouldBe("Ver en el BOE");
        sut.ShowAnswerCommand.CanExecute(null).ShouldBeFalse();
        sut.RateCommand.CanExecute(true).ShouldBeTrue();
    }

    [Fact]
    public async Task ShowAnswerCommand_CardWithoutDetails_HidesOptionalParts()
    {
        GivenDeck(0, new FlashcardResponse(Guid.NewGuid(), Guid.NewGuid(), "Tema 1", "¿Plazo?", "Un mes", null, null, null));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ShowAnswerCommand.Execute(null);

        sut.HasExplanation.ShouldBeFalse();
        sut.HasLegalReference.ShouldBeFalse();
        sut.HasSourceUrl.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RateCommand_Rated_SendsReviewAndMovesToNextCardFront(bool knew)
    {
        var first = Card(1);
        GivenDeck(0, first, Card(2));
        GivenRating();
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.ShowAnswerCommand.Execute(null);

        await sut.RateCommand.ExecuteAsync(knew);

        await _api.Received(1).ReviewFlashcardAsync(
            Arg.Is<FlashcardReviewRequest>(r => r.QuestionId == first.QuestionId && r.Knew == knew),
            Arg.Any<CancellationToken>());
        sut.ProgressText.ShouldBe("Tarjeta 2 de 2");
        sut.Statement.ShouldBe("Enunciado 2");
        sut.IsAnswerShown.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
        sut.LastProgress.ShouldNotBeNull();
        sut.LastProgress.AnsweredToday.ShouldBe(1);
    }

    [Fact]
    public async Task RateCommand_InFlight_DisablesButtonsUntilItEnds()
    {
        GivenDeck(0, Card(1), Card(2));
        var pending = new TaskCompletionSource<FlashcardReviewResponse>();
        _api.ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>()).Returns(pending.Task);
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.ShowAnswerCommand.Execute(null);

        var run = sut.RateCommand.ExecuteAsync(true);

        sut.IsBusy.ShouldBeTrue();
        sut.RateCommand.CanExecute(true).ShouldBeFalse();
        await sut.RateCommand.ExecuteAsync(false);
        await _api.Received(1).ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>());
        pending.SetResult(new FlashcardReviewResponse(new DailyProgressResponse(1, 10, false, 1), new XpGainResponse(2, 0, 100, 1, false)));
        await run;
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task RateCommand_ConnectivityError_StaysOnCardAndAllowsRetry()
    {
        GivenDeck(0, Card(1), Card(2));
        _api.ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.ShowAnswerCommand.Execute(null);

        await sut.RateCommand.ExecuteAsync(true);

        sut.ErrorMessage.ShouldBe("Sin conexión: no se ha guardado. Vuelve a intentarlo.");
        sut.ProgressText.ShouldBe("Tarjeta 1 de 2");
        sut.IsAnswerShown.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
        sut.ShowLoadError.ShouldBeFalse();
        sut.RateCommand.CanExecute(true).ShouldBeTrue();

        GivenRating();
        await sut.RateCommand.ExecuteAsync(true);

        sut.HasError.ShouldBeFalse();
        sut.ProgressText.ShouldBe("Tarjeta 2 de 2");
    }

    [Fact]
    public async Task RateCommand_ServerError_StaysOnCardWithApiMessage()
    {
        GivenDeck(0, Card(1));
        _api.ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync(HttpStatusCode.BadRequest, """{"title":"x","status":400,"code":"flashcard.not_eligible","detail":"Esta pregunta no se puede repasar como tarjeta."}"""));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.ShowAnswerCommand.Execute(null);

        await sut.RateCommand.ExecuteAsync(false);

        sut.HasError.ShouldBeTrue();
        sut.IsFinished.ShouldBeFalse();
        sut.IsAnswerShown.ShouldBeTrue();
    }

    [Fact]
    public async Task RateCommand_LastCard_ShowsSummaryWithKnewCount()
    {
        GivenDeck(0, Card(1), Card(2), Card(3));
        GivenRating();
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        foreach (var knew in new[] { true, false, true })
        {
            sut.ShowAnswerCommand.Execute(null);
            await sut.RateCommand.ExecuteAsync(knew);
        }

        sut.IsFinished.ShouldBeTrue();
        sut.ShowCard.ShouldBeFalse();
        sut.SummaryText.ShouldBe("Lo sabías 2 de 3");
        sut.HasGoalMetText.ShouldBeFalse();
    }

    [Fact]
    public async Task RateCommand_GoalMetOnAnyCard_SummaryAddsGoalMet()
    {
        GivenDeck(0, Card(1), Card(2));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        GivenRating(goalMetNow: true, answeredToday: 10);
        sut.ShowAnswerCommand.Execute(null);
        await sut.RateCommand.ExecuteAsync(true);
        GivenRating(goalMetNow: false, answeredToday: 11);
        sut.ShowAnswerCommand.Execute(null);
        await sut.RateCommand.ExecuteAsync(true);

        sut.IsFinished.ShouldBeTrue();
        sut.HasGoalMetText.ShouldBeTrue();
        sut.GoalMetText.ShouldBe("¡Objetivo diario cumplido!");
        sut.LastProgress!.AnsweredToday.ShouldBe(11);
    }

    [Fact]
    public async Task FinishCommand_Executed_NavigatesBackWithoutConfirmation()
    {
        GivenDeck(0, Card(1));
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.FinishCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Back);
        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
    }

    [Fact]
    public async Task OpenSourceUrlCommand_ValidUrl_OpensIt()
    {
        var sut = CreateSut();

        await sut.OpenSourceUrlCommand.ExecuteAsync("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565");

        await _linkOpener.Received(1).OpenAsync(Arg.Is<Uri>(u => u.Host == "www.boe.es"));
    }

    [Fact]
    public async Task OpenSourceUrlCommand_InvalidUrl_ShowsAlert()
    {
        var sut = CreateSut();

        await sut.OpenSourceUrlCommand.ExecuteAsync("http://evil.example/x");

        await _linkOpener.DidNotReceiveWithAnyArgs().OpenAsync(default!);
        await _dialogs.Received(1).AlertAsync(SourceLinkTextsAlertTitle, Arg.Any<string>());
    }

    private const string SourceLinkTextsAlertTitle = "Enlace";
}
