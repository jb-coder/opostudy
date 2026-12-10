using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Flashcards;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Flashcards;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class FlashcardsNotesViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly Guid _examId = Guid.NewGuid();

    private static FlashcardResponse Card(int number) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Tema 1", $"Enunciado {number}", $"Respuesta {number}", "Explicación", "art. 1", null);

    private async Task<FlashcardsViewModel> LoadedAsync(params FlashcardResponse[] cards)
    {
        _api.GetFlashcardsAsync(_examId, Arg.Any<FlashcardSource>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new FlashcardDeckResponse(cards, 0));
        var sut = new FlashcardsViewModel(
            _api,
            Substitute.For<INavigationService>(),
            Substitute.For<IDialogService>(),
            Substitute.For<IScreenReaderAnnouncer>(),
            ReminderTestSupport.CreateService(new FakeReminderStore()),
            _offline.State,
            Substitute.For<IExternalLinkOpener>(),
            _notes,
            NullLogger<FlashcardsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.QuizTitle] = "Tarjetas" });
        await sut.OnAppearingAsync();
        return sut;
    }

    private void GivenNote(FlashcardResponse card, string text) =>
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, string> { [card.QuestionId] = text });

    [Fact]
    public async Task ShowNote_CardWithNote_IsHiddenUntilTheAnswerIsShown()
    {
        var card = Card(1);
        GivenNote(card, "Mi regla");
        var sut = await LoadedAsync(card);

        sut.HasNote.ShouldBeTrue();
        sut.ShowNote.ShouldBeFalse();

        sut.ShowAnswerCommand.Execute(null);

        sut.ShowNote.ShouldBeTrue();
        sut.Note.ShouldBe("Mi regla");
    }

    [Fact]
    public async Task ShowNote_CardWithoutNote_NeverShows()
    {
        var sut = await LoadedAsync(Card(1));

        sut.ShowAnswerCommand.Execute(null);

        sut.HasNote.ShouldBeFalse();
        sut.ShowNote.ShouldBeFalse();
    }

    [Fact]
    public async Task Note_NextCard_ShowsThatCardsOwnNote()
    {
        var first = Card(1);
        var second = Card(2);
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, string> { [second.QuestionId] = "Solo la segunda" });
        _api.ReviewFlashcardAsync(Arg.Any<FlashcardReviewRequest>(), Arg.Any<CancellationToken>())
            .Returns(new FlashcardReviewResponse(
                new OpoStudy.Contracts.Progress.DailyProgressResponse(1, 10, false, 3),
                new OpoStudy.Contracts.Progress.XpGainResponse(2, 0, 100, 1, false)));
        var sut = await LoadedAsync(first, second);
        sut.HasNote.ShouldBeFalse();
        sut.ShowAnswerCommand.Execute(null);

        await sut.RateCommand.ExecuteAsync(true);

        sut.Note.ShouldBe("Solo la segunda");
        sut.ShowNote.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_NotesCannotBeRead_StillLoadsTheDeck()
    {
        _notes.GetManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var sut = await LoadedAsync(Card(1));

        sut.ShowCard.ShouldBeTrue();
        sut.HasNote.ShouldBeFalse();
    }
}
