using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Widgets;

using Refit;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Visual state of an answer option.</summary>
public enum OptionState
{
    Neutral,
    Correct,
    Incorrect,
    Dimmed,

    /// <summary>Chosen in a mock exam, not corrected yet.</summary>
    Selected,
}

/// <summary>An answer option of the current question.</summary>
public sealed partial class QuizOptionItem(Guid id, string letter, string text) : ObservableObject
{
    public Guid Id { get; } = id;

    public string Letter { get; } = letter;

    public string Text { get; } = text;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyPropertyChangedFor(nameof(HasStateText))]
    [NotifyPropertyChangedFor(nameof(IsCorrectState))]
    [NotifyPropertyChangedFor(nameof(IsIncorrectState))]
    [NotifyPropertyChangedFor(nameof(AccessibilityText))]
    public partial OptionState State { get; set; }

    /// <summary>Visible label of the state (next to an icon, so it is not conveyed by colour alone).</summary>
    public string StateText => State switch
    {
        OptionState.Correct => "Correcta",
        OptionState.Incorrect => "Tu respuesta",
        _ => string.Empty,
    };

    public bool HasStateText => StateText.Length > 0;

    public bool IsCorrectState => State == OptionState.Correct;

    public bool IsIncorrectState => State == OptionState.Incorrect;

    /// <summary>Letter, text and, once corrected, the state: what the screen reader says for the option.</summary>
    public string AccessibilityText => State switch
    {
        OptionState.Correct => $"Opción {Letter}: {Text}. Correcta",
        OptionState.Incorrect => $"Opción {Letter}: {Text}. Tu respuesta, incorrecta",
        _ => $"Opción {Letter}: {Text}",
    };
}

/// <summary>A line of the final summary.</summary>
public sealed record SummaryItem(
    int Number,
    string Statement,
    bool IsCorrect,
    string Explanation,
    string LegalReference,
    string? SelectedAnswer = null,
    string? CorrectAnswer = null,
    bool IsAnswered = true,
    string? SourceUrl = null,
    string? SourceChangeNotice = null,
    Guid QuestionId = default,
    string? Note = null)
{
    public const string UnansweredText = "Sin responder";

    /// <summary>The user has a note on the question (shown whether it was answered or not: the quiz is over).</summary>
    public bool HasNote => !string.IsNullOrEmpty(Note);

    public string NoteButtonText => QuestionNoteTexts.ButtonText(HasNote);

    /// <summary>The question has no answer (a finished quiz synchronized with gaps): it has no feedback.</summary>
    public bool IsUnanswered => !IsAnswered;

    public string ResultText => IsUnanswered ? UnansweredText : IsCorrect ? "Acertada" : "Fallada";

    public string SelectedAnswerText => $"Tu respuesta: {SelectedAnswer}";

    public string CorrectAnswerText => $"Respuesta correcta: {CorrectAnswer}";

    /// <summary>The user's answer is shown whenever there is one and its text is known.</summary>
    public bool ShowSelectedAnswer => IsAnswered && SelectedAnswer is not null;

    /// <summary>The correct answer is shown only after a wrong answer, where it differs from the user's.</summary>
    public bool ShowCorrectAnswer => !IsUnanswered && !IsCorrect && CorrectAnswer is not null;

    public bool IsIncorrect => !IsCorrect && !IsUnanswered;

    public string NumberedStatement => $"{Number}. {Statement}";

    public string ReferenceText => $"Fuente: {LegalReference}";

    /// <summary>The source link is offered with the details of a failed question, when it has a valid one.</summary>
    public bool HasSourceUrl => ShowDetails && SourceLinkTexts.TryGetUri(SourceUrl, out _);

    public string SourceLinkText => SourceLinkTexts.Label(SourceUrl);

    public string SourceLinkDescription => SourceLinkTexts.Description(SourceUrl);

    /// <summary>The question is under review because its norm changed; shown whether it was answered or not.</summary>
    public bool HasSourceChangeNotice => !string.IsNullOrEmpty(SourceChangeNotice);

    /// <summary>Failed questions show their explanation and legal reference.</summary>
    public bool ShowDetails => !IsCorrect && !IsUnanswered;
}

/// <summary>Quiz screen: one question at a time with immediate feedback, then a summary.</summary>
public sealed partial class QuizViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IDialogService dialogs,
    IScreenReaderAnnouncer announcer,
    ReminderService reminders,
    StudyWidgetService widget,
    IOfflineQuizService offlineQuizzes,
    IOfflineSynchronizer synchronizer,
    OfflineState offlineState,
    IExternalLinkOpener linkOpener,
    IAppLifecycle lifecycle,
    TimeProvider timeProvider,
    IPracticalCaseClockStore clocks,
    IQuestionNoteStore notes,
    ILogger<QuizViewModel> logger) : OfflineAwareViewModel(offlineState, announcer), IQueryReceiver
{
    /// <summary>Shown instead of the XP while the answer waits to be synchronized.</summary>
    public const string PendingXpText = "XP pendiente de sincronizar";

    /// <summary>Shown in the summary instead of the XP total of an offline quiz.</summary>
    public const string PendingSyncText = "Tus respuestas se sincronizarán cuando haya conexión.";

    private const string MissingQuizMessage = "No se ha podido abrir el test. Vuelve atrás e inténtalo de nuevo.";

    private const string AnotherQuizTitle = "Hacer otro test";

    private const string OptionalCommentMessage = "Cuéntanos qué pasa (opcional).";

    private const string NeedCommentMessage = "Cuéntanos qué está mal.";

    private const int CommentMaxLength = 500;

    // Time on the current question, from showing it to tapping an option. It stops while the app is in the background
    // or another page is on top, so the time away is not counted.
    private readonly QuestionStopwatch _stopwatch = new(timeProvider);

    /// <summary>The time of the whole test of a practical case (countdown included); independent of the per-question stopwatch.</summary>
    public PracticalCaseClockViewModel Clock { get; } = new(clocks, timeProvider, dialogs, PracticalCaseTexts.TimeUpNoticeTest);

    private bool _questionInProgress;

    private bool _pageVisible = true;

    private bool _appStopped;

    private Guid _quizId;

    private Guid _examId;

    private Guid? _topicId;

    private bool _isReview;

    private bool _isLeaving;

    private List<QuestionState> _questions = [];

    /// <summary>The user's notes on the questions of this quiz by question id.</summary>
    private Dictionary<Guid, string> _noteTexts = [];

    private int _index;

    private int _correctCount;
    private int _quizXp;

    private int _incorrectCount;

    /// <summary>The quiz as the server sent it, needed to adopt it locally if the connection drops.</summary>
    private QuizResponse? _quiz;

    public ObservableCollection<QuizOptionItem> Options { get; } = [];

    /// <summary>
    /// Whether the quiz is corrected with the local copy. Once true it stays true until the quiz is left,
    /// so the answers of one quiz are never split between the server and the queue.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOffline { get; set; }

    public override bool ShowOfflineBanner => IsOffline || base.ShowOfflineBanner;

    public override string OfflineBannerText => IsOffline ? OfflineState.BannerText : base.OfflineBannerText;

    partial void OnIsOfflineChanged(bool value)
    {
        RaiseOfflineChanged();
        OnPropertyChanged(nameof(ShowQuestionActions));
        OnPropertyChanged(nameof(CanBookmark));
        OnPropertyChanged(nameof(ShowReportOnly));
    }

    /// <summary>Bookmarking and reporting need the server: they are hidden while the quiz is corrected locally.</summary>
    public bool ShowQuestionActions => !IsOffline;

    /// <summary>
    /// Whether the current question can be bookmarked. The questions of a practical case cannot:
    /// without the common statement they do not make sense on their own.
    /// </summary>
    public bool CanBookmark => !IsOffline && !IsPracticalCase;

    /// <summary>The question actions when the bookmark button is hidden (only "Reportar").</summary>
    public bool ShowReportOnly => ShowQuestionActions && !CanBookmark;

    /// <summary>Whether this is the test of a practical case (it has a common statement and works only online).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBookmark))]
    [NotifyPropertyChangedFor(nameof(ShowReportOnly))]
    public partial bool IsPracticalCase { get; set; }

    /// <summary>The time spent on the test of a practical case, shown in the summary; <c>null</c> when it was not measured.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTimeSpent))]
    public partial string? TimeSpentText { get; set; }

    public bool HasTimeSpent => !string.IsNullOrEmpty(TimeSpentText);

    /// <summary>
    /// Collapsible common statement of a practical case; <c>null</c> in any other quiz.
    /// Expanded while nothing is answered and collapsed once the first answer is given; the user can toggle it any time.
    /// </summary>
    [ObservableProperty]
    public partial GradingBlock? CaseStatement { get; set; }

    /// <summary>Whether the current question is bookmarked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BookmarkText))]
    [NotifyPropertyChangedFor(nameof(BookmarkDescription))]
    [NotifyPropertyChangedFor(nameof(HeaderDetailText))]
    public partial bool IsCurrentBookmarked { get; set; }

    public string BookmarkText => IsCurrentBookmarked ? "Marcada" : "Marcar";

    public string BookmarkDescription => IsCurrentBookmarked ? "Quitar marca" : "Marcar pregunta";

    /// <summary>Header line under the topic name: "Pregunta N de M", plus "Marcada" so the bookmark state is not conveyed by colour alone.</summary>
    public string HeaderDetailText => IsCurrentBookmarked ? $"{ProgressText} · Marcada" : ProgressText;

    /// <summary>A bookmark or report call is in progress.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleBookmarkCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReportCommand))]
    public partial bool IsActionBusy { get; set; }


    [ObservableProperty]
    public partial string QuizTitle { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQuestionVisible))]
    [NotifyPropertyChangedFor(nameof(ShowLoadError))]
    public partial bool IsLoaded { get; set; }

    /// <summary>Whether the quiz itself is being loaded (not while an answer is sent).</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQuestionVisible))]
    public partial bool IsFinished { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderDetailText))]
    public partial string ProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial string ScoreText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentStatement { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnswerCommand))]
    [NotifyPropertyChangedFor(nameof(CanChooseConfidence))]
    [NotifyPropertyChangedFor(nameof(ShowNoteSection))]
    [NotifyPropertyChangedFor(nameof(ShowNoteCard))]
    public partial bool IsAnswered { get; set; }

    /// <summary>Optional confidence marked before answering (<see cref="ConfidenceChoice"/>); <c>null</c> when nothing is marked.</summary>
    [ObservableProperty]
    public partial string? Confidence { get; set; }

    /// <summary>Whether the confidence picker is shown: only while the question is not answered.</summary>
    public bool CanChooseConfidence => !IsAnswered;

    [RelayCommand]
    private void ToggleConfidence(string? choice) => Confidence = ConfidenceChoice.Toggle(Confidence, choice);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIncorrect))]
    public partial bool IsCorrect { get; set; }

    /// <summary>Whether the answer shown is wrong (only meaningful while <see cref="IsAnswered"/>).</summary>
    public bool IsIncorrect => !IsCorrect;

    /// <summary>The user's note on the current question; empty when there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCurrentNote))]
    [NotifyPropertyChangedFor(nameof(ShowNoteCard))]
    [NotifyPropertyChangedFor(nameof(NoteButtonText))]
    public partial string CurrentNote { get; set; } = string.Empty;

    public bool HasCurrentNote => CurrentNote.Length > 0;

    /// <summary>The note area (card and button) appears only once the question is answered, never before.</summary>
    public bool ShowNoteSection => IsAnswered;

    public bool ShowNoteCard => IsAnswered && HasCurrentNote;

    public string NoteButtonText => QuestionNoteTexts.ButtonText(HasCurrentNote);

    [ObservableProperty]
    public partial string FeedbackTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Explanation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LegalReferenceText { get; set; } = string.Empty;

    /// <summary>Link to the text of the legal source of the answered question; <c>null</c> when it has none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSourceUrl))]
    [NotifyPropertyChangedFor(nameof(SourceLinkText))]
    [NotifyPropertyChangedFor(nameof(SourceLinkDescription))]
    public partial string? SourceUrl { get; set; }

    public bool HasSourceUrl => SourceLinkTexts.TryGetUri(SourceUrl, out _);

    public string SourceLinkText => SourceLinkTexts.Label(SourceUrl);

    public string SourceLinkDescription => SourceLinkTexts.Description(SourceUrl);

    /// <summary>Notice of the current question when its norm changed and it is under review; <c>null</c> otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSourceChangeNotice))]
    public partial string? SourceChangeNotice { get; set; }

    public bool HasSourceChangeNotice => !string.IsNullOrEmpty(SourceChangeNotice);

    /// <summary>Goal-met line of the notice (shown with the <c>Correct</c> icon); empty when the answer did not meet the daily goal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGoalMetText))]
    [NotifyPropertyChangedFor(nameof(GoalNotice))]
    [NotifyPropertyChangedFor(nameof(HasGoalNotice))]
    public partial string GoalMetText { get; set; } = string.Empty;

    /// <summary>Level-up line of the notice (shown with the <c>Level</c> icon); empty when the answer did not level up.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLevelUpText))]
    [NotifyPropertyChangedFor(nameof(GoalNotice))]
    [NotifyPropertyChangedFor(nameof(HasGoalNotice))]
    public partial string LevelUpText { get; set; } = string.Empty;

    public bool HasGoalMetText => GoalMetText.Length > 0;

    public bool HasLevelUpText => LevelUpText.Length > 0;

    /// <summary>Non-blocking notice shown when the answer just sent met the daily goal and/or levelled up (one line each).</summary>
    public string GoalNotice => string.Join('\n', new[] { GoalMetText, LevelUpText }.Where(line => line.Length > 0));

    public bool HasGoalNotice => GoalNotice.Length > 0;

    /// <summary>XP label of the answer shown (e.g. "+10 XP"); empty when the XP is unknown (answer from an earlier session).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasXpText))]
    public partial string XpText { get; set; } = string.Empty;

    public bool HasXpText => XpText.Length > 0;

    /// <summary>XP earned by the answers given on this screen, shown in the summary.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuizXpText))]
    public partial string QuizXpText { get; set; } = string.Empty;

    /// <summary>False when no XP was earned on this screen (e.g. a resumed quiz with no new answers).</summary>
    public bool HasQuizXpText => QuizXpText.Length > 0;

    [ObservableProperty]
    public partial string NextButtonText { get; set; } = "Siguiente pregunta";

    /// <summary>Text of the first summary button: "Seguir repasando" when a review still has mistakes left.</summary>
    [ObservableProperty]
    public partial string AnotherQuizText { get; set; } = AnotherQuizTitle;

    /// <summary>Mistakes left after a review (summary only); empty when unknown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMistakesLeftText))]
    public partial string MistakesLeftText { get; set; } = string.Empty;

    public bool HasMistakesLeftText => MistakesLeftText.Length > 0;

    [ObservableProperty]
    public partial string ResultText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PercentageText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<SummaryItem> SummaryItems { get; set; } = [];

    /// <summary>Whether the question view (as opposed to the loading state or the summary) is shown.</summary>
    public bool IsQuestionVisible => IsLoaded && !IsFinished;

    /// <summary>Whether the quiz could not be loaded (error with retry).</summary>
    public bool ShowLoadError => HasError && !IsLoaded;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (query.TryGetValue(QueryKeys.QuizId, out var id))
        {
            _quizId = id switch
            {
                Guid guid => guid,
                string text when Guid.TryParse(text, out var parsed) => parsed,
                _ => _quizId,
            };
        }

        if (query.TryGetValue(QueryKeys.QuizTitle, out var title) && title is string quizTitle)
        {
            QuizTitle = quizTitle;
        }
    }

    public override async Task OnAppearingAsync()
    {
        ListenToOfflineState();
        lifecycle.Stopped -= OnAppStopped;
        lifecycle.Resumed -= OnAppResumed;
        lifecycle.Stopped += OnAppStopped;
        lifecycle.Resumed += OnAppResumed;
        notes.Changed -= OnNoteChanged;
        notes.Changed += OnNoteChanged;
        _pageVisible = true;
        _appStopped = false;
        ResumeTimer();
        ResumeClock();
        if (IsLoaded)
        {
            await ReloadNotesAsync(PageToken);
            return;
        }

        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    public override void OnDisappearing()
    {
        notes.Changed -= OnNoteChanged;
        lifecycle.Stopped -= OnAppStopped;
        lifecycle.Resumed -= OnAppResumed;
        _pageVisible = false;
        _stopwatch.Pause();
        Clock.Pause();
        Clock.Save();
        base.OnDisappearing();
    }

    private void OnAppStopped(object? sender, EventArgs e)
    {
        _appStopped = true;
        _stopwatch.Pause();
        Clock.Pause();
        Clock.Save();
    }

    private void OnAppResumed(object? sender, EventArgs e)
    {
        _appStopped = false;
        ResumeTimer();
        ResumeClock();
    }

    /// <summary>Measures the practical case time only with the page on screen and the app in the foreground (loading may finish in the background).</summary>
    private void ResumeClock()
    {
        if (_pageVisible && !_appStopped)
        {
            Clock.Resume();
        }
    }

    /// <summary>Continues the time of the question in progress, if the page is on screen.</summary>
    private void ResumeTimer()
    {
        if (_questionInProgress && _pageVisible)
        {
            _stopwatch.Resume();
        }
    }

    protected override void OnErrorMessageChanged() => OnPropertyChanged(nameof(ShowLoadError));

    protected override void OnBusyChanged()
    {
        LoadCommand.NotifyCanExecuteChanged();
        AnswerCommand.NotifyCanExecuteChanged();
        AnotherQuizCommand.NotifyCanExecuteChanged();
        GoHomeCommand.NotifyCanExecuteChanged();
        RetakeCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (_quizId == Guid.Empty)
        {
            ErrorMessage = MissingQuizMessage;
            return;
        }

        IsBusy = true;
        IsLoading = true;
        try
        {
            // A quiz created or adopted offline is always opened locally: the server does not know it (or not all of it).
            var local = await FindLocalQuizAsync(cancellationToken);
            if (local is not null)
            {
                IsOffline = true;
                ApplyQuiz(local);
            }
            else
            {
                try
                {
                    ApplyQuiz(await api.GetQuizAsync(_quizId, cancellationToken));
                    OfflineState.ReportSuccess();
                }
                catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    OfflineState.ReportConnectivityFailure();
                    throw;
                }
            }

            await LoadNotesAsync(cancellationToken);
            ShowFirstPending();
            StartClock();
            IsLoaded = true;
            if (IsFinished)
            {
                await LoadMistakesLeftAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAnswer))]
    private async Task AnswerAsync(QuizOptionItem option, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(option);

        var question = _questions[_index];
        IsBusy = true;
        ErrorMessage = null;
        ClearNotice();

        // The time stops when the option is tapped; the server applies the cap of 5 minutes.
        _stopwatch.Pause();
        _questionInProgress = false;
        var timeSpentMs = QuestionStopwatch.ToMilliseconds(_stopwatch.Elapsed);
        try
        {
            if (IsOffline)
            {
                await AnswerOfflineAsync(question, option, timeSpentMs, cancellationToken);
                return;
            }

            var response = await api.SubmitAnswerAsync(_quizId, new SubmitAnswerRequest(question.QuestionId, option.Id, Confidence, timeSpentMs), cancellationToken);
            OfflineState.ReportSuccess();
            question.Feedback = response.Feedback;
            question.XpText = LevelCard.AnswerXpText(response.Xp);
            XpText = question.XpText;
            _quizXp += response.Xp.Gained;
            _correctCount = response.CorrectCount;
            _incorrectCount = response.IncorrectCount;
            ShowFeedback(response.Feedback);
            UpdateProgress();
            reminders.UpdateFromProgress(response.DailyProgress);
            GoalMetText = LevelCard.GoalMetLine(response.DailyProgress, response.Xp);
            LevelUpText = LevelCard.LevelUpLine(response.Xp);
            AnnounceResult();
            CollapseStatementAfterFirstAnswer();
            if (!IsPracticalCase)
            {
                await RecordMistakeAnswerAsync(question.QuestionId, response.Feedback.IsCorrect, cancellationToken);
            }
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            await ResyncAsync(question.QuestionId, cancellationToken);
        }
        // The test of a practical case is never adopted locally: it needs the server, so the error is shown and the answer can be retried.
        catch (Exception ex) when (!IsOffline && !IsPracticalCase && ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            // The connection dropped in the middle of the quiz: from here on it is corrected locally.
            LogAnswerFailed(ex, ex.GetType().FullName);
            OfflineState.ReportConnectivityFailure();
            try
            {
                await AdoptCurrentQuizAsync(cancellationToken);
                await AnswerOfflineAsync(question, option, timeSpentMs, cancellationToken);
            }
            catch (Exception inner) when (inner is not OperationCanceledException)
            {
                LogAnswerFailed(inner, inner.GetType().FullName);
                ErrorMessage = ApiErrorMessages.From(inner);
            }
        }
        catch (Exception ex)
        {
            LogAnswerFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
            if (!IsAnswered)
            {
                // The answer did not go through: the question is still open and keeps counting.
                _questionInProgress = true;
                ResumeTimer();
            }
        }
    }

    /// <summary>Updates the local copy of the mistakes with an online answer. A failure is only logged.</summary>
    private async Task RecordMistakeAnswerAsync(Guid questionId, bool isCorrect, CancellationToken cancellationToken)
    {
        try
        {
            await offlineQuizzes.RecordAnswerAsync(_examId, questionId, isCorrect, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogMistakesCopyFailed(ex, ex.GetType().FullName);
        }
    }

    /// <summary>The local copy of the quiz, or null when it is not stored (a normal online quiz) or cannot be read.</summary>
    private async Task<QuizResponse?> FindLocalQuizAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await offlineQuizzes.GetAsync(_quizId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            return null;
        }
    }

    /// <summary>Stores the quiz, with the answers given so far, in the local database. Adopting twice does nothing.</summary>
    private async Task AdoptCurrentQuizAsync(CancellationToken cancellationToken)
    {
        if (_quiz is not { } quiz)
        {
            throw new InvalidOperationException("The quiz has not been loaded.");
        }

        var current = quiz with
        {
            CorrectCount = _correctCount,
            IncorrectCount = _incorrectCount,
            Questions = [.. _questions.Select(q => q.ToResponse())],
        };
        await offlineQuizzes.AdoptAsync(current, QuizTitle, cancellationToken);
    }

    private async Task AnswerOfflineAsync(QuestionState question, QuizOptionItem option, int timeSpentMs, CancellationToken cancellationToken)
    {
        var result = await offlineQuizzes.AnswerAsync(_quizId, question.QuestionId, option.Id, Confidence, timeSpentMs, cancellationToken);
        IsOffline = true;
        question.Feedback = result.Feedback;
        question.XpText = PendingXpText;
        XpText = PendingXpText;
        _correctCount = result.CorrectCount;
        _incorrectCount = result.IncorrectCount;
        ShowFeedback(result.Feedback);
        UpdateProgress();
        AnnounceResult();
        if (result.QuizFinished && OfflineState.HasInternet)
        {
            // Not awaited: the user should not wait for the server to see the result.
            _ = synchronizer.SyncAsync(CancellationToken.None);
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseActions))]
    private async Task ToggleBookmarkAsync(CancellationToken cancellationToken)
    {
        var question = _questions[_index];
        var bookmark = !question.IsBookmarked;
        ErrorMessage = null;
        IsActionBusy = true;
        SetBookmarked(question, bookmark);
        try
        {
            await (bookmark
                ? api.BookmarkQuestionAsync(question.QuestionId, cancellationToken)
                : api.UnbookmarkQuestionAsync(question.QuestionId, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogBookmarkFailed(ex, ex.GetType().FullName);
            SetBookmarked(question, !bookmark);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsActionBusy = false;
        }
    }

    private void SetBookmarked(QuestionState question, bool value)
    {
        question.IsBookmarked = value;
        if (_questions[_index] == question)
        {
            IsCurrentBookmarked = value;
        }
    }

    /// <summary>Asks for a reason and a comment and sends the report of the current question.</summary>
    [RelayCommand(CanExecute = nameof(CanUseActions))]
    private async Task ReportAsync(CancellationToken cancellationToken)
    {
        var question = _questions[_index];
        ErrorMessage = null;
        IsActionBusy = true;
        try
        {
            var label = await dialogs.ChooseAsync("¿Qué le pasa a esta pregunta?", "Cancelar", QuestionReportReasons.Labels);
            if (label is null || QuestionReportReasons.ReasonOf(label) is not { } reason)
            {
                return;
            }

            var requiresComment = QuestionReportReasons.RequiresComment(reason);
            var comment = await AskCommentAsync(requiresComment ? NeedCommentMessage : OptionalCommentMessage);
            if (comment is not null && requiresComment && comment.Length == 0)
            {
                comment = await AskCommentAsync(NeedCommentMessage);
            }

            if (comment is null || (requiresComment && comment.Length == 0))
            {
                return;
            }

            await api.ReportQuestionAsync(question.QuestionId, new CreateQuestionReportRequest(reason, comment.Length == 0 ? null : comment), cancellationToken);
            await dialogs.AlertAsync("Gracias", "Revisaremos la pregunta.");
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            await dialogs.AlertAsync("Pregunta reportada", ApiErrorMessages.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogReportFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsActionBusy = false;
        }
    }

    /// <summary>The trimmed comment, <c>""</c> if left empty, or <c>null</c> if the user cancelled.</summary>
    private async Task<string?> AskCommentAsync(string message)
    {
        var text = await dialogs.PromptAsync("Reportar pregunta", message, "Enviar", "Cancelar", "Comentario", CommentMaxLength);
        return text?.Trim();
    }

    private bool CanUseActions() => !IsActionBusy;

    private bool CanAnswer(QuizOptionItem? option) => IsNotBusy && !IsAnswered;

    [RelayCommand]
    private async Task NextAsync()
    {
        ErrorMessage = null;
        var next = FindNextPending(_index);
        if (next < 0)
        {
            ShowSummary();
            Announce($"Test terminado. {ResultText}");
            try
            {
                await LoadMistakesLeftAsync(PageToken);
            }
            catch (OperationCanceledException)
            {
                // The page went away before the mistakes arrived.
            }

            return;
        }

        ShowQuestion(next);
    }

    /// <summary>Back button (toolbar and Android): asks first when the quiz is started and not finished.</summary>
    [RelayCommand]
    private async Task BackAsync()
    {
        // A double tap must not open two dialogs (ExecuteAsync ignores AllowConcurrentExecutions).
        if (_isLeaving)
        {
            return;
        }

        _isLeaving = true;
        try
        {
            var started = !IsFinished && _questions.Any(q => q.Feedback is not null);
            if (started)
            {
                var leave = await dialogs.ConfirmAsync(
                    "¿Salir del test?",
                    "Tus respuestas se guardan y podrás continuarlo desde el inicio.",
                    "Salir",
                    "Seguir con el test");
                if (!leave)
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

    /// <summary>After a review, shows how many mistakes are left. A failure only omits the line.</summary>
    private async Task LoadMistakesLeftAsync(CancellationToken cancellationToken)
    {
        MistakesLeftText = string.Empty;
        AnotherQuizText = AnotherQuizTitle;
        if (!_isReview)
        {
            return;
        }

        MistakeSummaryResponse? summary = null;
        if (!IsOffline)
        {
            try
            {
                summary = await api.GetMistakesAsync(_examId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMistakesFailed(ex, ex.GetType().FullName);
                if (!ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    return;
                }
            }
        }

        if (summary is null)
        {
            try
            {
                summary = await offlineQuizzes.GetKnownMistakesAsync(_examId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMistakesCopyFailed(ex, ex.GetType().FullName);
            }

            if (summary is null)
            {
                return;
            }
        }

        var left = _topicId is { } topicId
            ? summary.Topics.FirstOrDefault(t => t.TopicId == topicId)?.Count ?? 0
            : summary.Total;
        MistakesLeftText = QuizTitles.MistakesLeftText(left);
        AnotherQuizText = left > 0 ? "Seguir repasando" : AnotherQuizTitle;
    }

    /// <summary>
    /// Whether the summary offers "Repetir test": any quiz with questions except mock exams, official exams and practical cases.
    /// </summary>
    public bool CanRetake => _quiz is { Questions.Count: > 0 } quiz
        && quiz.Mode is not (QuizTitles.MockExamMode or QuizTitles.OfficialExamMode or QuizTitles.PracticalCaseMode);

    /// <summary>
    /// Creates a new quiz with the questions of this one in another order and opens it in place of this page.
    /// A quiz opened locally is retaken offline; otherwise the server does it, with the local copy as a fallback without connection.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task RetakeAsync(CancellationToken cancellationToken)
    {
        if (!CanRetake || _quiz is not { } quiz)
        {
            return;
        }

        ErrorMessage = null;
        IsBusy = true;
        try
        {
            QuizResponse retake;
            if (IsOffline)
            {
                retake = await RetakeOfflineAsync(quiz, cancellationToken);
            }
            else
            {
                try
                {
                    retake = await api.RetakeQuizAsync(_quizId, cancellationToken);
                }
                catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    LogRetakeFailed(ex, ex.GetType().FullName);
                    OfflineState.ReportConnectivityFailure();
                    retake = await RetakeOfflineAsync(quiz, cancellationToken);
                }
            }

            // Replaces this page so going back does not land on the finished quiz. Two steps on purpose: Shell treats
            // "../quiz" from a quiz page as the same stack and only re-applies the query to this page, which stays finished.
            await navigation.GoToAsync(Routes.Back);
            await navigation.GoToAsync(
                Routes.Quiz,
                new Dictionary<string, object> { [QueryKeys.QuizId] = retake.Id, [QueryKeys.QuizTitle] = QuizTitles.Retake });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogRetakeFailed(ex, ex.GetType().FullName);
            ErrorMessage = ex is OfflineQuizException ? ex.Message : ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task<QuizResponse> RetakeOfflineAsync(QuizResponse quiz, CancellationToken cancellationToken) =>
        offlineQuizzes.CreateRetakeAsync(_examId, _topicId, [.. quiz.Questions.Select(q => q.QuestionId)], cancellationToken);

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private Task AnotherQuizAsync() => NavigateAsync(Routes.Back);

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private Task GoHomeAsync() => NavigateAsync(Routes.Root(Routes.Home));

    /// <summary>Navigates while busy, so a quick tap on the other summary button cannot navigate twice.</summary>
    private async Task NavigateAsync(string route)
    {
        IsBusy = true;
        try
        {
            await navigation.GoToAsync(route);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Reloads the quiz after a conflict (the question was already answered) and keeps going from there.</summary>
    private async Task ResyncAsync(Guid questionId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyQuiz(await api.GetQuizAsync(_quizId, cancellationToken));
            var answeredIndex = _questions.FindIndex(q => q.QuestionId == questionId && q.Feedback is not null);
            if (answeredIndex >= 0)
            {
                ShowQuestion(answeredIndex);
            }
            else
            {
                ShowFirstPending();
                if (IsFinished)
                {
                    await LoadMistakesLeftAsync(cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            LogAnswerFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
    }

    /// <summary>Starts the time of a practical case test, unless it is already finished (nothing to measure then).</summary>
    private void StartClock()
    {
        if (IsFinished || _quiz?.PracticalCase is not { EstimatedMinutes: > 0 } practicalCase)
        {
            return;
        }

        Clock.Start(_quizId, practicalCase.EstimatedMinutes, () => _questions.Any(q => q.Feedback is not null), Announce);
        ResumeClock();
    }

    private void ApplyQuiz(QuizResponse quiz)
    {
        var firstLoad = _quiz is null;
        _quiz = quiz;
        IsPracticalCase = quiz.PracticalCase is not null;
        if (quiz.PracticalCase is { } practicalCase)
        {
            if (QuizTitle.Length == 0)
            {
                QuizTitle = practicalCase.Title;
            }

            // Only the first load decides whether it starts expanded; a reload after a conflict keeps what the user chose.
            if (firstLoad || CaseStatement is null)
            {
                var anyAnswered = quiz.Questions.Any(q => q.Feedback is not null);
                CaseStatement = new GradingBlock("Enunciado del supuesto", practicalCase.Statement) { IsExpanded = !anyAnswered };
            }
        }
        else
        {
            CaseStatement = null;
        }

        _questions = [.. quiz.Questions.OrderBy(q => q.Order).Select(q => new QuestionState(q))];
        _correctCount = quiz.CorrectCount;
        _incorrectCount = quiz.IncorrectCount;
        _examId = quiz.ExamId;
        _topicId = quiz.TopicId;
        _isReview = quiz.Mode == QuizTitles.ReviewMode;
        OnPropertyChanged(nameof(CanRetake));
    }

    /// <summary>The statement of a practical case folds away when the first answer is given, to leave room for the questions.</summary>
    private void CollapseStatementAfterFirstAnswer()
    {
        if (CaseStatement is not null && _questions.Count(q => q.Feedback is not null) == 1)
        {
            CaseStatement.IsExpanded = false;
        }
    }

    private void ShowFirstPending()
    {
        var pending = FindPendingFrom(0);
        if (pending < 0)
        {
            ShowSummary();
            return;
        }

        IsFinished = false;
        ShowQuestion(pending);
    }

    /// <summary>Index of the next unanswered question after <paramref name="index"/>, wrapping around; -1 if none is left.</summary>
    private int FindNextPending(int index)
    {
        var next = FindPendingFrom(index + 1);
        if (next >= 0)
        {
            return next;
        }

        var first = FindPendingFrom(0);
        return first == index ? -1 : first;
    }

    private int FindPendingFrom(int start)
    {
        for (var i = Math.Max(start, 0); i < _questions.Count; i++)
        {
            if (_questions[i].Feedback is null)
            {
                return i;
            }
        }

        return -1;
    }

    private void ClearNotice()
    {
        GoalMetText = string.Empty;
        LevelUpText = string.Empty;
    }

    /// <summary>Says the result of the answer just given (the screen shows it without navigating): correct or not, the right option and the goal or level-up notice, if any.</summary>
    private void AnnounceResult()
    {
        var correct = Options.FirstOrDefault(o => o.State == OptionState.Correct);
        var message = IsCorrect || correct is null
            ? FeedbackTitle
            : $"{FeedbackTitle}. La respuesta correcta es la opción {correct.Letter}";
        foreach (var notice in new[] { GoalMetText, LevelUpText })
        {
            if (notice.Length > 0)
            {
                message = message.EndsWith('.') || message.EndsWith('!') || message.EndsWith('?')
                    ? $"{message} {notice}"
                    : $"{message}. {notice}";
            }
        }

        Announce(message);
    }

    private void ShowQuestion(int index)
    {
        ClearNotice();
        _index = index;
        var question = _questions[index];

        CurrentStatement = question.Statement;
        Options.Clear();
        var letter = 'A';
        foreach (var option in question.Options.OrderBy(o => o.Order))
        {
            Options.Add(new QuizOptionItem(option.Id, letter.ToString(), option.Text));
            letter++;
        }

        IsCurrentBookmarked = question.IsBookmarked;
        CurrentNote = _noteTexts.GetValueOrDefault(question.QuestionId, string.Empty);
        IsAnswered = false;
        Confidence = null;
        IsCorrect = false;
        FeedbackTitle = string.Empty;
        Explanation = string.Empty;
        LegalReferenceText = string.Empty;
        SourceUrl = null;
        SourceChangeNotice = question.SourceChangeNotice;
        XpText = question.XpText;
        NextButtonText = FindNextPending(index) < 0 ? "Ver resultado" : "Siguiente pregunta";

        // Only a question that is still open is timed; going back to an answered one measures nothing.
        _stopwatch.Reset();
        _questionInProgress = question.Feedback is null;
        ResumeTimer();

        if (question.Feedback is { } feedback)
        {
            ShowFeedback(feedback);
        }

        UpdateProgress();
    }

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
    private void ShowFeedback(AnswerFeedback feedback)
    {
        foreach (var option in Options)
        {
            option.State = option.Id == feedback.CorrectOptionId
                ? OptionState.Correct
                : option.Id == feedback.SelectedOptionId ? OptionState.Incorrect : OptionState.Dimmed;
        }

        IsCorrect = feedback.IsCorrect;
        FeedbackTitle = feedback.IsCorrect ? "¡Correcto!" : "Incorrecto";
        Explanation = feedback.Explanation;
        LegalReferenceText = $"Fuente: {feedback.LegalReference}";
        SourceUrl = feedback.SourceUrl;
        IsAnswered = true;
    }

    private void UpdateProgress()
    {
        var total = _questions.Count;
        ProgressText = $"Pregunta {_index + 1} de {total}";
        var answered = _questions.Count(q => q.Feedback is not null);
        Progress = total == 0 ? 0 : (double)answered / total;
        ScoreText = FormatScore(_correctCount, _incorrectCount);
    }

    private static string FormatScore(int correct, int incorrect) => QuizTitles.ScoreText(correct, incorrect);

    private static string? OptionText(QuestionState question, Guid? optionId) =>
        optionId is { } id ? question.Options.FirstOrDefault(o => o.Id == id)?.Text : null;

    private void ShowSummary()
    {
        var total = _questions.Count;
        var correct = _questions.Count(q => q.Feedback is { IsCorrect: true });
        ResultText = $"{correct} de {total} correctas";
        var percentage = total == 0 ? 0 : (int)Math.Round(correct * 100.0 / total, MidpointRounding.AwayFromZero);
        PercentageText = string.Create(CultureInfo.InvariantCulture, $"{percentage} %");
        SummaryItems = BuildSummaryItems();
        QuizXpText = IsOffline ? PendingSyncText : _quizXp > 0 ? LevelCard.QuizTotalText(_quizXp) : string.Empty;
        Progress = 1;
        ScoreText = FormatScore(_correctCount, _incorrectCount);
        if (Clock.IsAvailable && _quiz?.PracticalCase is { } practicalCase)
        {
            TimeSpentText = PracticalCaseTexts.TimeSpentLine(Clock.Elapsed, practicalCase.EstimatedMinutes);
            Clock.Close();
        }

        IsFinished = true;
        _ = RefreshDueReviewsAsync();
    }

    /// <summary>Updates the due reviews of the home screen widget. Fire-and-forget: it never throws and needs network.</summary>
    private async Task RefreshDueReviewsAsync()
    {
        try
        {
            var summary = await api.GetDueReviewsAsync();
            var count = summary.Exams.FirstOrDefault(e => e.ExamId == _examId)?.Count ?? 0;
            widget.SaveDueReviews(count);
        }
        catch (Exception ex)
        {
            LogDueReviewsFailed(ex, ex.GetType().FullName);
        }
    }

    private IReadOnlyList<SummaryItem> BuildSummaryItems() =>
    [
        .. _questions.Select((q, i) => new SummaryItem(
            i + 1,
            q.Statement,
            q.Feedback?.IsCorrect ?? false,
            q.Feedback?.Explanation ?? string.Empty,
            q.Feedback?.LegalReference ?? string.Empty,
            OptionText(q, q.Feedback?.SelectedOptionId),
            OptionText(q, q.Feedback?.CorrectOptionId),
            IsAnswered: q.Feedback is not null,
            SourceUrl: q.Feedback?.SourceUrl,
            SourceChangeNotice: q.SourceChangeNotice,
            QuestionId: q.QuestionId,
            Note: _noteTexts.GetValueOrDefault(q.QuestionId))),
    ];

    /// <summary>Reads the notes of every question of the quiz from the local database. A failure only leaves the notes out.</summary>
    private async Task LoadNotesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var found = await notes.GetManyAsync([.. _questions.Select(q => q.QuestionId)], cancellationToken);
            _noteTexts = found.ToDictionary(n => n.Key, n => n.Value);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotesFailed(ex, ex.GetType().FullName);
            _noteTexts = [];
        }
    }

    /// <summary>Reads the notes again (the page is back on screen, perhaps after the editor) and refreshes what is shown.</summary>
    private async Task ReloadNotesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await LoadNotesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // The page went away before the notes arrived.
            return;
        }

        if (_questions.Count > 0)
        {
            CurrentNote = _noteTexts.GetValueOrDefault(_questions[_index].QuestionId, string.Empty);
        }

        if (IsFinished)
        {
            SummaryItems = BuildSummaryItems();
        }
    }

    private void OnNoteChanged(object? sender, Guid questionId) => _ = RefreshNoteAsync(questionId);

    /// <summary>Reads one note again after the editor saved it, and updates the question or the summary that shows it.</summary>
    private async Task RefreshNoteAsync(Guid questionId)
    {
        try
        {
            var text = await notes.GetAsync(questionId);
            if (string.IsNullOrEmpty(text))
            {
                _noteTexts.Remove(questionId);
            }
            else
            {
                _noteTexts[questionId] = text;
            }

            if (_questions.Count > 0 && _questions[_index].QuestionId == questionId)
            {
                CurrentNote = text ?? string.Empty;
            }

            if (IsFinished)
            {
                SummaryItems = BuildSummaryItems();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotesFailed(ex, ex.GetType().FullName);
        }
    }

    /// <summary>Opens the editor on the note of the current question (only once it is answered).</summary>
    [RelayCommand]
    private Task EditNoteAsync() =>
        IsAnswered && _questions.Count > 0 ? OpenNoteEditorAsync(_questions[_index]) : Task.CompletedTask;

    /// <summary>Opens the editor on the note of a question of the summary.</summary>
    [RelayCommand]
    private Task EditSummaryNoteAsync(SummaryItem? item)
    {
        var question = item is null ? null : _questions.Find(q => q.QuestionId == item.QuestionId);
        return question is null ? Task.CompletedTask : OpenNoteEditorAsync(question);
    }

    private Task OpenNoteEditorAsync(QuestionState question)
    {
        // The title is the context only for a quiz by topic; otherwise the store completes it from the offline copy.
        var contextTitle = _topicId is not null && _quiz?.Mode == "ByTopic" ? QuizTitle : null;
        var draft = new QuestionNoteDraft(question.QuestionId, _examId, _topicId, contextTitle, question.Statement);
        return navigation.GoToAsync(Routes.NoteEditor, new Dictionary<string, object> { [QueryKeys.NoteDraft] = draft });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not update the widget reviews ({ExceptionType})")]
    private partial void LogDueReviewsFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the notes ({ExceptionType})")]
    private partial void LogNotesFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open a source link ({ExceptionType})")]
    private partial void LogOpenSourceUrlFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not retake the quiz ({ExceptionType})")]
    private partial void LogRetakeFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the quiz ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the mistakes left ({ExceptionType})")]
    private partial void LogMistakesFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not change the bookmark ({ExceptionType})")]
    private partial void LogBookmarkFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not report the question ({ExceptionType})")]
    private partial void LogReportFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not submit the answer ({ExceptionType})")]
    private partial void LogAnswerFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not use the local copy of the mistakes ({ExceptionType})")]
    private partial void LogMistakesCopyFailed(Exception exception, string? exceptionType);

    private sealed class QuestionState(QuizQuestionResponse source)
    {
        public Guid QuestionId { get; } = source.QuestionId;

        public string Statement { get; } = source.Statement;

        public IReadOnlyList<QuizOptionResponse> Options { get; } = source.Options;

        public AnswerFeedback? Feedback { get; set; } = source.Feedback;

        public bool IsBookmarked { get; set; } = source.IsBookmarked;

        public string? SourceChangeNotice { get; } = SourceChangeTexts.NoticeOrNull(source.SourceChangedOn);

        public string XpText { get; set; } = string.Empty;

        /// <summary>The question as the API sends it, with the feedback known now.</summary>
        public QuizQuestionResponse ToResponse() => source with { Feedback = Feedback, IsBookmarked = IsBookmarked };
    }
}