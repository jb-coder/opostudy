using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Progress;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.Flashcards;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// Flashcard screen (spec 0068): the statement on the front, the answer on the back, and a self-assessment that is sent at once.
/// It needs the server: there is no local copy and no queue of ratings.
/// </summary>
public sealed partial class FlashcardsViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IDialogService dialogs,
    IScreenReaderAnnouncer announcer,
    ReminderService reminders,
    OfflineState offlineState,
    IExternalLinkOpener linkOpener,
    IQuestionNoteStore notes,
    ILogger<FlashcardsViewModel> logger) : ViewModelBase(announcer), IQueryReceiver
{
    private Guid _examId;

    private Guid? _topicId;

    private FlashcardSource _source = FlashcardSource.All;

    private int _count = 20;

    private List<FlashcardResponse> _cards = [];

    private Dictionary<Guid, string> _noteTexts = [];

    private int _index;

    private int _knewCount;

    private bool _goalMet;

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>Whether the deck is being requested.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCard))]
    [NotifyPropertyChangedFor(nameof(ShowEmpty))]
    [NotifyPropertyChangedFor(nameof(ShowLoadError))]
    public partial bool IsLoaded { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCard))]
    [NotifyPropertyChangedFor(nameof(ShowEmpty))]
    public partial bool IsFinished { get; set; }

    [ObservableProperty]
    public partial string EmptyText { get; set; } = FlashcardTexts.EmptyDeck;

    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TopicName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Statement { get; set; } = string.Empty;

    /// <summary>Whether the back of the card is shown. The state is ours: the page only animates the change.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnswerHidden))]
    [NotifyPropertyChangedFor(nameof(ShowNote))]
    [NotifyCanExecuteChangedFor(nameof(ShowAnswerCommand))]
    [NotifyCanExecuteChangedFor(nameof(RateCommand))]
    public partial bool IsAnswerShown { get; set; }

    public bool IsAnswerHidden => !IsAnswerShown;

    [ObservableProperty]
    public partial string Answer { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExplanation))]
    public partial string Explanation { get; set; } = string.Empty;

    public bool HasExplanation => Explanation.Length > 0;

    /// <summary>The user's note on the card's question (read only here); empty when there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    [NotifyPropertyChangedFor(nameof(ShowNote))]
    public partial string Note { get; set; } = string.Empty;

    public bool HasNote => Note.Length > 0;

    /// <summary>The note appears with the back of the card, under the explanation.</summary>
    public bool ShowNote => IsAnswerShown && HasNote;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLegalReference))]
    public partial string LegalReferenceText { get; set; } = string.Empty;

    public bool HasLegalReference => LegalReferenceText.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSourceUrl))]
    [NotifyPropertyChangedFor(nameof(SourceLinkText))]
    [NotifyPropertyChangedFor(nameof(SourceLinkDescription))]
    public partial string? SourceUrl { get; set; }

    public bool HasSourceUrl => SourceLinkTexts.TryGetUri(SourceUrl, out _);

    public string SourceLinkText => SourceLinkTexts.Label(SourceUrl);

    public string SourceLinkDescription => SourceLinkTexts.Description(SourceUrl);

    /// <summary>Last daily progress the server sent after a rating; <c>null</c> until the first one.</summary>
    [ObservableProperty]
    public partial DailyProgressResponse? LastProgress { get; set; }

    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGoalMetText))]
    public partial string GoalMetText { get; set; } = string.Empty;

    public bool HasGoalMetText => GoalMetText.Length > 0;

    /// <summary>A card is on screen (not loading, not empty, not finished).</summary>
    public bool ShowCard => IsLoaded && !IsFinished && _cards.Count > 0;

    public bool ShowEmpty => IsLoaded && _cards.Count == 0;

    /// <summary>The deck could not be loaded (error with retry).</summary>
    public bool ShowLoadError => HasError && !IsLoaded;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (query.TryGetValue(QueryKeys.ExamId, out var exam) && ParseGuid(exam) is { } examId)
        {
            _examId = examId;
        }

        _topicId = query.TryGetValue(QueryKeys.TopicId, out var topic) ? ParseGuid(topic) : null;

        if (query.TryGetValue(QueryKeys.FlashcardSource, out var source))
        {
            _source = source switch
            {
                FlashcardSource value => value,
                string text when Enum.TryParse<FlashcardSource>(text, ignoreCase: true, out var parsed) => parsed,
                _ => _source,
            };
        }

        if (query.TryGetValue(QueryKeys.FlashcardCount, out var count))
        {
            _count = count switch
            {
                int value => value,
                string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => _count,
            };
        }

        if (query.TryGetValue(QueryKeys.QuizTitle, out var title) && title is string titleText)
        {
            Title = titleText;
        }
    }

    private static Guid? ParseGuid(object value) => value switch
    {
        Guid guid => guid,
        string text when Guid.TryParse(text, out var parsed) => parsed,
        _ => null,
    };

    public override async Task OnAppearingAsync()
    {
        // The deck is built once: coming back from another page (e.g. the browser) must not reshuffle it.
        if (!IsLoaded && LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    protected override void OnErrorMessageChanged() => OnPropertyChanged(nameof(ShowLoadError));

    protected override void OnBusyChanged()
    {
        LoadCommand.NotifyCanExecuteChanged();
        RateCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (_examId == Guid.Empty)
        {
            ErrorMessage = FlashcardTexts.MissingExam;
            return;
        }

        IsBusy = true;
        IsLoading = true;
        try
        {
            var deck = await api.GetFlashcardsAsync(_examId, _source, _topicId, _count, cancellationToken);
            offlineState.ReportSuccess();
            _cards = [.. deck.Cards];
            _noteTexts = await ReadNotesAsync(cancellationToken);
            _index = 0;
            _knewCount = 0;
            _goalMet = false;
            EmptyText = deck.ExcludedCount > 0
                ? $"{FlashcardTexts.EmptyDeck} {FlashcardTexts.Excluded(deck.ExcludedCount)}"
                : FlashcardTexts.EmptyDeck;
            IsFinished = false;
            ShowCurrent();
            IsLoaded = true;
            RefreshCardState();
            if (_cards.Count == 0)
            {
                Announce(EmptyText);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            if (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
            {
                offlineState.ReportConnectivityFailure();
                ErrorMessage = FlashcardTexts.NeedsConnection;
            }
            else
            {
                ErrorMessage = ApiErrorMessages.From(ex);
            }
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    /// <summary>Turns the card over. The tap on the card and the button run it too; once shown it does nothing.</summary>
    [RelayCommand(CanExecute = nameof(CanShowAnswer))]
    private void ShowAnswer() => IsAnswerShown = true;

    private bool CanShowAnswer() => ShowCard && !IsAnswerShown;

    /// <summary>Sends the self-assessment ("I knew it" or not) and moves to the next card, or to the summary after the last.</summary>
    [RelayCommand(CanExecute = nameof(CanRate))]
    private async Task RateAsync(bool knew, CancellationToken cancellationToken)
    {
        // ExecuteAsync does not check CanExecute: guard against a double tap while the rating is being sent.
        if (!CanRate())
        {
            return;
        }

        var card = _cards[_index];
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var response = await api.ReviewFlashcardAsync(new FlashcardReviewRequest(card.QuestionId, knew), cancellationToken);
            offlineState.ReportSuccess();
            LastProgress = response.Daily;
            reminders.UpdateFromProgress(response.Daily);
            if (knew)
            {
                _knewCount++;
            }

            _goalMet |= response.Daily.GoalMetNow;
            Advance();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Same card, answer still shown: the rating can be retried.
            LogRateFailed(ex, ex.GetType().FullName);
            if (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
            {
                offlineState.ReportConnectivityFailure();
                ErrorMessage = FlashcardTexts.RateOffline;
            }
            else
            {
                ErrorMessage = ApiErrorMessages.From(ex);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRate() => ShowCard && IsAnswerShown && IsNotBusy;

    /// <summary>Leaves the screen. No confirmation: every rating is already saved.</summary>
    [RelayCommand]
    private Task FinishAsync() => navigation.GoToAsync(Routes.Back);

    /// <summary>Opens the link to the legal source in the system browser. Only allowed https links are opened.</summary>
    [RelayCommand]
    private async Task OpenSourceUrlAsync(string? url)
    {
        if (!SourceLinkTexts.TryGetUri(url, out var uri))
        {
            await dialogs.AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
            return;
        }

        try
        {
            await linkOpener.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            LogOpenSourceUrlFailed(ex, ex.GetType().FullName);
            await dialogs.AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
        }
    }

    private void Advance()
    {
        _index++;
        if (_index >= _cards.Count)
        {
            ShowSummary();
            return;
        }

        ShowCurrent();
    }

    /// <summary>Shows the front of the current card (or clears the card when the deck is empty).</summary>
    private void ShowCurrent()
    {
        IsAnswerShown = false;
        if (_index >= _cards.Count)
        {
            ProgressText = string.Empty;
            TopicName = string.Empty;
            Statement = string.Empty;
            Answer = string.Empty;
            Explanation = string.Empty;
            LegalReferenceText = string.Empty;
            Note = string.Empty;
            SourceUrl = null;
            return;
        }

        var card = _cards[_index];
        ProgressText = FlashcardTexts.Progress(_index + 1, _cards.Count);
        TopicName = card.TopicName;
        Statement = card.Statement;
        Answer = card.Answer;
        Explanation = card.Explanation ?? string.Empty;
        LegalReferenceText = string.IsNullOrWhiteSpace(card.LegalReference) ? string.Empty : $"Fuente: {card.LegalReference}";
        Note = _noteTexts.GetValueOrDefault(card.QuestionId, string.Empty);
        SourceUrl = card.SourceUrl;
        RefreshCardState();
    }

    /// <summary>The card visibility depends on the deck, which is not observable: raise it by hand with the commands that use it.</summary>
    private void RefreshCardState()
    {
        OnPropertyChanged(nameof(ShowCard));
        OnPropertyChanged(nameof(ShowEmpty));
        ShowAnswerCommand.NotifyCanExecuteChanged();
        RateCommand.NotifyCanExecuteChanged();
    }

    private void ShowSummary()
    {
        SummaryText = FlashcardTexts.Summary(_knewCount, _cards.Count);
        GoalMetText = _goalMet ? FlashcardTexts.GoalMet : string.Empty;
        IsAnswerShown = false;
        IsFinished = true;
        RefreshCardState();
        Announce(_goalMet ? $"{SummaryText}. {GoalMetText}" : SummaryText);
    }

    /// <summary>The notes of the deck's questions from the local database. A failure only leaves them out.</summary>
    private async Task<Dictionary<Guid, string>> ReadNotesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var found = await notes.GetManyAsync([.. _cards.Select(c => c.QuestionId)], cancellationToken);
            return found.ToDictionary(n => n.Key, n => n.Value);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotesFailed(ex, ex.GetType().FullName);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the notes ({ExceptionType})")]
    private partial void LogNotesFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the flashcards ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not rate the flashcard ({ExceptionType})")]
    private partial void LogRateFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open a source link ({ExceptionType})")]
    private partial void LogOpenSourceUrlFailed(Exception exception, string? exceptionType);
}
