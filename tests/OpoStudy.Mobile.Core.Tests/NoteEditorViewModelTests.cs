using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class NoteEditorViewModelTests
{
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();
    private readonly QuestionNoteDraft _draft = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Tema 1", "¿Cuál es el plazo?");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<NoteEditorViewModel> OpenAsync(string? currentNote)
    {
        _notes.GetAsync(_draft.QuestionId, Arg.Any<CancellationToken>()).Returns(currentNote);
        var sut = new NoteEditorViewModel(_navigation, _notes, _dialogs, _announcer, NullLogger<NoteEditorViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.NoteDraft] = _draft });
        await sut.OnAppearingAsync();
        return sut;
    }

    [Fact]
    public async Task OnAppearingAsync_QuestionWithNote_ShowsItAndOffersToDeleteIt()
    {
        var sut = await OpenAsync("Regla");

        sut.Text.ShouldBe("Regla");
        sut.HasNote.ShouldBeTrue();
        sut.Statement.ShouldBe("¿Cuál es el plazo?");
        sut.CounterText.ShouldBe("5/1000");
        sut.HasChanges.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_QuestionWithoutNote_StartsEmptyWithoutDeleteOption()
    {
        var sut = await OpenAsync(null);

        sut.Text.ShouldBeEmpty();
        sut.HasNote.ShouldBeFalse();
        sut.CounterText.ShouldBe("0/1000");
    }

    [Fact]
    public async Task OnAppearingAsync_ReadFails_ShowsTheError()
    {
        _notes.GetAsync(_draft.QuestionId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = new NoteEditorViewModel(_navigation, _notes, _dialogs, _announcer, NullLogger<NoteEditorViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.NoteDraft] = _draft });

        await sut.OnAppearingAsync();

        sut.HasError.ShouldBeTrue();
        sut.SaveCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public void SaveCommand_BeforeTheNoteIsLoaded_CannotRun()
    {
        var sut = new NoteEditorViewModel(_navigation, _notes, _dialogs, _announcer, NullLogger<NoteEditorViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.NoteDraft] = _draft });

        sut.SaveCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Text_Changes_UpdatesTheCounterAndTheChangeFlag()
    {
        var sut = await OpenAsync("Regla");

        sut.Text = "Regla nueva";

        sut.CounterText.ShouldBe("11/1000");
        sut.HasChanges.ShouldBeTrue();
    }

    [Fact]
    public async Task HasChanges_OnlyBlanksAdded_IsFalse()
    {
        var sut = await OpenAsync("Regla");

        sut.Text = "  Regla \n";

        sut.HasChanges.ShouldBeFalse();
    }

    [Fact]
    public async Task SaveCommand_SavesTheTextAndClosesTheEditor()
    {
        var sut = await OpenAsync(null);
        sut.Text = "Un truco";

        await sut.SaveCommand.ExecuteAsync(null);

        await _notes.Received(1).SaveAsync(_draft, "Un truco", Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Back);
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task SaveCommand_EmptyText_SavesItSoTheStoreDeletesTheNote()
    {
        var sut = await OpenAsync("Antes");
        sut.Text = string.Empty;

        await sut.SaveCommand.ExecuteAsync(null);

        await _notes.Received(1).SaveAsync(_draft, string.Empty, Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task SaveCommand_LimitReached_ShowsTheErrorAndStaysOpen()
    {
        _notes.SaveAsync(Arg.Any<QuestionNoteDraft>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new QuestionNoteException("Has llegado al máximo de 2000 notas."));
        var sut = await OpenAsync(null);
        sut.Text = "Otra";

        await sut.SaveCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe("Has llegado al máximo de 2000 notas.");
        sut.Text.ShouldBe("Otra");
        sut.IsBusy.ShouldBeFalse();
        await _navigation.DidNotReceive().GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_DeletesTheNoteAndCloses()
    {
        _dialogs.ConfirmAsync("¿Borrar la nota?", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = await OpenAsync("Regla");

        await sut.DeleteCommand.ExecuteAsync(null);

        await _notes.Received(1).SaveAsync(_draft, null, Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task DeleteCommand_NotConfirmed_KeepsTheNote()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var sut = await OpenAsync("Regla");

        await sut.DeleteCommand.ExecuteAsync(null);

        await _notes.DidNotReceiveWithAnyArgs().SaveAsync(default!, default, Ct);
        await _navigation.DidNotReceive().GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task CancelCommand_WithoutChanges_ClosesWithoutAsking()
    {
        var sut = await OpenAsync("Regla");

        await sut.CancelCommand.ExecuteAsync(null);

        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task CancelCommand_WithChangesDiscarded_Closes()
    {
        _dialogs.ConfirmAsync("¿Descartar los cambios?", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = await OpenAsync("Regla");
        sut.Text = "Otra cosa";

        await sut.CancelCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Back);
        await _notes.DidNotReceiveWithAnyArgs().SaveAsync(default!, default, Ct);
    }

    [Fact]
    public async Task CancelCommand_WithChangesNotDiscarded_StaysInTheEditor()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var sut = await OpenAsync(null);
        sut.Text = "Algo escrito";

        await sut.CancelCommand.ExecuteAsync(null);

        await _navigation.DidNotReceive().GoToAsync(Routes.Back);
        sut.Text.ShouldBe("Algo escrito");
    }
}
