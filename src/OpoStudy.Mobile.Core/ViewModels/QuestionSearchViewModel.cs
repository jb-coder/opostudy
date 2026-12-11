using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Search;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>An option of a result: its text and whether it is the correct one (shown with an icon and the word "Correcta").</summary>
public sealed class QuestionSearchOptionItem(QuestionSearchOptionResponse option)
{
    public string Text => option.Text;

    public bool IsCorrect => option.IsCorrect;

    public static string CorrectText => QuestionSearchTexts.Correct;

    /// <summary>What the screen reader says: the text, and "Correcta" for the right one.</summary>
    public string Description => option.IsCorrect ? $"{QuestionSearchTexts.Correct}: {option.Text}" : option.Text;
}

/// <summary>A result of the search that expands in place to show the answer, the explanation and the user's note.</summary>
public sealed partial class QuestionSearchItem : ObservableObject
{
    public QuestionSearchItem(QuestionSearchResultResponse result, string? note)
    {
        Result = result;
        Options = [.. result.Options.Select(o => new QuestionSearchOptionItem(o))];
        NoteText = note;
    }

    public QuestionSearchResultResponse Result { get; }

    public Guid QuestionId => Result.QuestionId;

    public string Statement => Result.Statement;

    public IReadOnlyList<QuestionSearchOptionItem> Options { get; }

    public string? Explanation => string.IsNullOrWhiteSpace(Result.Explanation) ? null : Result.Explanation;

    public bool HasExplanation => Explanation is not null;

    public string? LegalReference => string.IsNullOrWhiteSpace(Result.LegalReference) ? null : Result.LegalReference;

    public bool HasLegalReference => LegalReference is not null;

    public string? NoteText { get; }

    public bool HasNote => !string.IsNullOrEmpty(NoteText);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description), nameof(Hint), nameof(CollapsedStatementLines))]
    public partial bool IsExpanded { get; set; }

    /// <summary>The statement shows at most 3 lines while collapsed and in full once expanded.</summary>
    // int.MaxValue rather than -1: on Android, -1 with TailTruncation turns the label into a single line.
    public int CollapsedStatementLines => IsExpanded ? int.MaxValue : 3;

    /// <summary>Description for the screen reader: the statement and "desplegado" / "plegado".</summary>
    public string Description => QuestionSearchTexts.ItemDescription(Statement, IsExpanded);

    public string Hint => IsExpanded ? QuestionSearchTexts.CollapseHint : QuestionSearchTexts.ExpandHint;
}

/// <summary>The results of a topic, in relevance order.</summary>
public sealed class QuestionSearchGroup : List<QuestionSearchItem>
{
    public QuestionSearchGroup(int topicNumber, string topicTitle, IEnumerable<QuestionSearchItem> items)
        : base(items)
    {
        TopicNumber = topicNumber;
        // The content titles already start with "Tema N.", as in the topic list.
        Title = topicTitle;
        CountText = QuestionSearchTexts.QuestionCount(Count);
    }

    public int TopicNumber { get; }

    public string Title { get; }

    public string CountText { get; }

    /// <summary>One element for the screen reader: "Tema 3. Título, 2 preguntas".</summary>
    public string Description => $"{Title}, {CountText}";
}

/// <summary>"Buscar preguntas": searches the questions of the exam online or in the offline copy and makes a quiz with the results (spec 0071).</summary>
public sealed partial class QuestionSearchViewModel(
    INavigationService navigation,
    IQuestionSearchService search,
    IQuestionNoteStore notes,
    IOpoStudyApi api,
    IOfflineQuizService offlineQuizzes,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    ILogger<QuestionSearchViewModel> logger) : OfflineAwareViewModel(offlineState, announcer), IQueryReceiver
{
    private Guid _examId;

    private CancellationTokenSource? _searchCancellation;

    private IReadOnlyList<Guid> _resultIds = [];

    public ObservableCollection<QuestionSearchGroup> Groups { get; } = [];

    [ObservableProperty]
    public partial string ExamName { get; set; } = string.Empty;

    /// <summary>What the user typed. It is searched only on <see cref="SearchCommand"/>.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The search is running.</summary>
    [ObservableProperty]
    public partial bool IsSearching { get; set; }

    /// <summary>A search finished, with or without results.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowHelp), nameof(ShowNoResults))]
    public partial bool HasSearched { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoResults))]
    [NotifyCanExecuteChangedFor(nameof(StartQuizCommand))]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial string CountText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasMore { get; set; }

    /// <summary>The results come from the offline copy.</summary>
    [ObservableProperty]
    public partial bool IsOfflineResult { get; set; }

    [ObservableProperty]
    public partial string NoResultsText { get; set; } = string.Empty;

    /// <summary>The initial state: nothing searched yet.</summary>
    public bool ShowHelp => !HasSearched && !IsSearching && !HasError;

    public bool ShowNoResults => HasSearched && !HasResults && !IsSearching && !HasError;

    public static string HelpText => QuestionSearchTexts.Help;

    public static string HasMoreText => QuestionSearchTexts.HasMore;

    public static string OfflineResultsText => QuestionSearchTexts.OfflineResults;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } examId)
        {
            _examId = examId;
        }

        if (query.TryGetValue(QueryKeys.ExamName, out var name) && name is string examName)
        {
            ExamName = examName;
        }
    }

    public override Task OnAppearingAsync()
    {
        ListenToOfflineState();
        return Task.CompletedTask;
    }

    public override void OnDisappearing()
    {
        CancelSearch();
        base.OnDisappearing();
    }

    protected override void OnBusyChanged()
    {
        StartQuizCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowHelp));
        OnPropertyChanged(nameof(ShowNoResults));
    }

    protected override void OnErrorMessageChanged()
    {
        OnPropertyChanged(nameof(ShowHelp));
        OnPropertyChanged(nameof(ShowNoResults));
    }

    partial void OnIsSearchingChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowHelp));
        OnPropertyChanged(nameof(ShowNoResults));
    }

    private void CancelSearch()
    {
        var cancellation = _searchCancellation;
        _searchCancellation = null;
        if (cancellation is not null)
        {
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }

    /// <summary>Expands a result, or folds it back.</summary>
    [RelayCommand]
    private static void ToggleItem(QuestionSearchItem? item)
    {
        if (item is not null)
        {
            item.IsExpanded = !item.IsExpanded;
        }
    }

    /// <summary>
    /// Searches the typed text (the keyboard's search button). A new search cancels the previous one; a text shorter than the minimum is not searched.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SearchAsync()
    {
        CancelSearch();
        var text = (SearchText ?? string.Empty).Trim();
        ClearResults();
        if (text.Length < QuestionSearchTexts.MinLength)
        {
            IsSearching = false;
            HasSearched = false;
            ErrorMessage = QuestionSearchTexts.TooShort;
            return;
        }

        if (_examId == Guid.Empty)
        {
            return;
        }

        if (text.Length > QuestionSearchTexts.MaxLength)
        {
            text = text[..QuestionSearchTexts.MaxLength];
        }

        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(PageToken);
        _searchCancellation = cancellation;
        var token = cancellation.Token;
        ErrorMessage = null;
        IsSearching = true;
        try
        {
            var result = await search.SearchAsync(_examId, text, token);
            var response = result.Response;
            var noteTexts = await ReadNotesAsync(response.Results, token);
            token.ThrowIfCancellationRequested();

            ShowResults(response, noteTexts, text);
            IsOfflineResult = result.IsOffline;
            Announce(response.Results.Count == 0 ? NoResultsText : CountText);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer search, or the page went away.
        }
        catch (QuestionSearchException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            LogSearchFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            // A newer search owns the state; when none does (this one finished or the page went away) the spinner stops.
            if (_searchCancellation is null || ReferenceEquals(_searchCancellation, cancellation))
            {
                IsSearching = false;
            }

            if (ReferenceEquals(_searchCancellation, cancellation))
            {
                _searchCancellation = null;
                cancellation.Dispose();
            }
        }
    }

    private void ClearResults()
    {
        Groups.Clear();
        _resultIds = [];
        HasResults = false;
        HasMore = false;
        IsOfflineResult = false;
        CountText = string.Empty;
        NoResultsText = string.Empty;
        HasSearched = false;
        ErrorMessage = null;
    }

    private void ShowResults(QuestionSearchResponse response, IReadOnlyDictionary<Guid, string> noteTexts, string text)
    {
        var groups = response.Results
            .Select((r, i) => (Result: r, Rank: i))
            .GroupBy(x => (x.Result.TopicId, x.Result.TopicNumber, x.Result.TopicTitle))
            .OrderBy(g => g.Key.TopicNumber)
            .Select(g => new QuestionSearchGroup(
                g.Key.TopicNumber,
                g.Key.TopicTitle,
                g.OrderBy(x => x.Rank).Select(x => new QuestionSearchItem(x.Result, noteTexts.GetValueOrDefault(x.Result.QuestionId)))));
        foreach (var group in groups)
        {
            Groups.Add(group);
        }

        _resultIds = [.. response.Results.Select(r => r.QuestionId)];
        HasMore = response.HasMore;
        CountText = QuestionSearchTexts.QuestionCount(response.Results.Count);
        NoResultsText = QuestionSearchTexts.NoResults(text);
        HasResults = response.Results.Count > 0;
        HasSearched = true;
    }

    /// <summary>The user's notes of the results, read from the local database. A failure only hides the notes.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> ReadNotesAsync(IReadOnlyList<QuestionSearchResultResponse> results, CancellationToken cancellationToken)
    {
        if (results.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        try
        {
            return await notes.GetManyAsync([.. results.Select(r => r.QuestionId)], cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotesFailed(ex, ex.GetType().FullName);
            return new Dictionary<Guid, string>();
        }
    }

    private bool CanStart() => IsNotBusy && HasResults;

    /// <summary>
    /// Creates a quiz with the results. Online, the server builds it; without connection or if the connection drops,
    /// it is built from the local copy.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartQuizAsync(CancellationToken cancellationToken)
    {
        var questionIds = _resultIds.Take(QuestionSearchTexts.MaxQuizQuestions).ToList();
        if (questionIds.Count == 0)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            QuizResponse? quiz = null;
            if (!OfflineState.IsOffline)
            {
                try
                {
                    quiz = await api.CreateQuizAsync(
                        new CreateQuizRequest(_examId, null, questionIds.Count, QuestionIds: questionIds),
                        cancellationToken);
                    OfflineState.ReportSuccess();
                }
                catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    LogCreateFailed(ex, ex.GetType().FullName);
                    OfflineState.ReportConnectivityFailure();
                }
            }

            quiz ??= await offlineQuizzes.CreateSearchAsync(_examId, questionIds, cancellationToken);
            await navigation.GoToAsync(
                Routes.Quiz,
                new Dictionary<string, object> { [QueryKeys.QuizId] = quiz.Id, [QueryKeys.QuizTitle] = QuizTitles.Search });
        }
        catch (OfflineQuizException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCreateFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not search the questions ({ExceptionType})")]
    private partial void LogSearchFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the notes of the results ({ExceptionType})")]
    private partial void LogNotesFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the quiz of the results ({ExceptionType})")]
    private partial void LogCreateFailed(Exception exception, string? exceptionType);
}
