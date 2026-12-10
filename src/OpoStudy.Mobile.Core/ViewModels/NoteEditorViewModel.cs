using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// Modal editor of the personal note of a question (spec 0069). It works on the local database, so it behaves the same without connection.
/// Saving an empty text deletes the note.
/// </summary>
public sealed partial class NoteEditorViewModel(
    INavigationService navigation,
    IQuestionNoteStore notes,
    IDialogService dialogs,
    IScreenReaderAnnouncer announcer,
    ILogger<NoteEditorViewModel> logger) : ViewModelBase(announcer), IQueryReceiver
{
    private QuestionNoteDraft? _draft;

    private bool _isLoaded;

    private bool _isLeaving;

    /// <summary>The saved text when the editor opened; empty when the question had no note.</summary>
    private string _original = string.Empty;

    [ObservableProperty]
    public partial string Statement { get; set; } = string.Empty;

    /// <summary>The text being written. Two-way bound to the editor.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CounterText))]
    [NotifyPropertyChangedFor(nameof(HasChanges))]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>The question already had a note: "Borrar nota" is offered.</summary>
    [ObservableProperty]
    public partial bool HasNote { get; set; }

    public static int MaxLength => QuestionNoteTexts.MaxLength;

    public string CounterText => QuestionNoteTexts.Counter(Text.Length);

    /// <summary>The text differs from the saved one (ignoring blanks at both ends).</summary>
    public bool HasChanges => !string.Equals(Text.Trim(), _original, StringComparison.Ordinal);

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (query.TryGetValue(QueryKeys.NoteDraft, out var value) && value is QuestionNoteDraft draft)
        {
            _draft = draft;
            Statement = draft.Statement;
        }
    }

    public override async Task OnAppearingAsync()
    {
        if (_isLoaded || _draft is null)
        {
            return;
        }

        try
        {
            _original = await notes.GetAsync(_draft.QuestionId, PageToken) ?? string.Empty;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            return;
        }

        _isLoaded = true;
        HasNote = _original.Length > 0;
        Text = _original;
        SaveCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }

    protected override void OnBusyChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }

    private bool CanEdit() => IsNotBusy && _isLoaded && _draft is not null;

    /// <summary>Saves the text (an empty one deletes the note) and closes. The limit error is shown without closing.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task SaveAsync(CancellationToken cancellationToken) => PersistAsync(Text, cancellationToken);

    /// <summary>Asks for confirmation and deletes the note.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task DeleteAsync(CancellationToken cancellationToken)
    {
        var confirmed = await dialogs.ConfirmAsync(
            QuestionNoteTexts.DeleteTitle,
            QuestionNoteTexts.DeleteMessage,
            QuestionNoteTexts.DeleteAccept,
            QuestionNoteTexts.Cancel);
        if (confirmed)
        {
            await PersistAsync(null, cancellationToken);
        }
    }

    /// <summary>Closes the editor; with unsaved changes it asks first. Also the Android back button.</summary>
    [RelayCommand]
    private async Task CancelAsync()
    {
        // A double tap must not open two dialogs.
        if (_isLeaving)
        {
            return;
        }

        _isLeaving = true;
        try
        {
            if (HasChanges)
            {
                var discard = await dialogs.ConfirmAsync(
                    QuestionNoteTexts.DiscardTitle,
                    QuestionNoteTexts.DiscardMessage,
                    QuestionNoteTexts.DiscardAccept,
                    QuestionNoteTexts.DiscardCancel);
                if (!discard)
                {
                    return;
                }
            }

            await navigation.GoToAsync(Routes.Back);
        }
        finally
        {
            _isLeaving = false;
        }
    }

    private async Task PersistAsync(string? text, CancellationToken cancellationToken)
    {
        if (_draft is not { } draft)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await notes.SaveAsync(draft, text, cancellationToken);
            await navigation.GoToAsync(Routes.Back);
        }
        catch (QuestionNoteException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSaveFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the note ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save the note ({ExceptionType})")]
    private partial void LogSaveFailed(Exception exception, string? exceptionType);
}
