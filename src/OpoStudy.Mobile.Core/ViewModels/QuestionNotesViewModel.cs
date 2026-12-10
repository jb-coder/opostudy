using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A note of the list: the question it belongs to and what the user wrote.</summary>
public sealed class QuestionNoteItem(LocalQuestionNote note)
{
    public LocalQuestionNote Note { get; } = note;

    public Guid QuestionId => Note.QuestionId;

    public Guid? TopicId => Note.TopicId;

    /// <summary>Title of the topic, practical case or official exam of the question; empty when unknown.</summary>
    public string ContextTitle => Note.ContextTitle ?? string.Empty;

    public bool HasContextTitle => !string.IsNullOrEmpty(Note.ContextTitle);

    public string Statement => Note.Statement;

    public string Text => Note.Text;

    /// <summary>Second line of the row: "Tu nota: ...".</summary>
    public string DetailText => $"{QuestionNoteTexts.YourNote}: {Text}";
}

/// <summary>"Mis notas": the notes of the exam, read from the local database, and a quiz with their questions (spec 0069).</summary>
public sealed partial class QuestionNotesViewModel(
    INavigationService navigation,
    IQuestionNoteStore notes,
    IQuestionNoteSync sync,
    IOpoStudyApi api,
    IOfflineQuizService offlineQuizzes,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    ILogger<QuestionNotesViewModel> logger) : OfflineAwareViewModel(offlineState, announcer), IQueryReceiver
{
    private Guid _examId;

    private IReadOnlyList<LocalQuestionNote> _all = [];

    public ObservableCollection<QuestionNoteItem> Notes { get; } = [];

    [ObservableProperty]
    public partial string ExamName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    public partial bool IsEmpty { get; set; }

    public bool HasNotes => !IsEmpty;

    /// <summary>The quiz button: needs at least one note on a question of a topic.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartQuizCommand))]
    public partial bool CanStartQuiz { get; set; }

    /// <summary>Footer: how many notes the exam has.</summary>
    [ObservableProperty]
    public partial string CountText { get; set; } = string.Empty;

    /// <summary>Some notes belong to practical cases or official exams, which the quiz does not take.</summary>
    [ObservableProperty]
    public partial bool HasNotesWithoutTopic { get; set; }

    public static string NotesWithoutTopicText => QuestionNoteTexts.NotesWithoutTopic;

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

    public override async Task OnAppearingAsync()
    {
        ListenToOfflineState();
        notes.Changed -= OnNoteChanged;
        notes.Changed += OnNoteChanged;
        try
        {
            await LoadAsync(PageToken);
        }
        catch (OperationCanceledException)
        {
            // The page went away before the notes were read.
        }
    }

    public override void OnDisappearing()
    {
        notes.Changed -= OnNoteChanged;
        base.OnDisappearing();
    }

    protected override void OnBusyChanged() => StartQuizCommand.NotifyCanExecuteChanged();

    private void OnNoteChanged(object? sender, Guid questionId) => _ = ReloadAsync();

    /// <summary>Reads the list again after a note changed. A failure is shown like any load failure.</summary>
    private async Task ReloadAsync()
    {
        try
        {
            await LoadAsync(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Nothing to do: the next appearing reads the list again.
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (_examId == Guid.Empty)
        {
            return;
        }

        try
        {
            _all = await notes.ListAsync(_examId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            return;
        }

        ErrorMessage = null;
        Notes.Clear();
        foreach (var note in _all)
        {
            Notes.Add(new QuestionNoteItem(note));
        }

        IsEmpty = _all.Count == 0;
        var withTopic = _all.Count(n => n.TopicId is not null);
        CanStartQuiz = withTopic > 0;
        HasNotesWithoutTopic = withTopic < _all.Count;
        CountText = _all.Count == 0 ? string.Empty : QuestionNoteTexts.QuestionCount(_all.Count);
        StartQuizCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Opens the editor on a note.</summary>
    [RelayCommand]
    private Task OpenNoteAsync(QuestionNoteItem? item) =>
        item is null
            ? Task.CompletedTask
            : navigation.GoToAsync(Routes.NoteEditor, new Dictionary<string, object> { [QueryKeys.NoteDraft] = item.Note.ToDraft() });

    private bool CanStart() => IsNotBusy && CanStartQuiz;

    /// <summary>
    /// Creates a quiz with the questions of the notes. Online, the server builds it once the pending notes are sent;
    /// without connection, with notes still pending or if the connection drops, it is built from the local copy.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartQuizAsync(CancellationToken cancellationToken)
    {
        var questionIds = _all.Where(n => n.TopicId is not null).Select(n => n.QuestionId).ToList();
        if (questionIds.Count == 0)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            QuizResponse? quiz = null;
            if (!OfflineState.IsOffline && !await HasPendingAfterFlushAsync(cancellationToken))
            {
                try
                {
                    var count = Math.Min(questionIds.Count, QuestionNoteTexts.MaxQuizQuestions);
                    quiz = await api.CreateQuizAsync(new CreateQuizRequest(_examId, null, count, NotedOnly: true), cancellationToken);
                    OfflineState.ReportSuccess();
                }
                catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
                {
                    LogCreateFailed(ex, ex.GetType().FullName);
                    OfflineState.ReportConnectivityFailure();
                }
            }

            quiz ??= await offlineQuizzes.CreateNotesAsync(_examId, questionIds, cancellationToken);
            await navigation.GoToAsync(
                Routes.Quiz,
                new Dictionary<string, object> { [QueryKeys.QuizId] = quiz.Id, [QueryKeys.QuizTitle] = QuizTitles.Notes });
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

    /// <summary>Sends the pending notes. If that fails for any reason, it counts as still pending.</summary>
    private async Task<bool> HasPendingAfterFlushAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await sync.FlushAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFlushFailed(ex, ex.GetType().FullName);
            return true;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the notes ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the quiz of notes ({ExceptionType})")]
    private partial void LogCreateFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send the notes before the quiz ({ExceptionType})")]
    private partial void LogFlushFailed(Exception exception, string? exceptionType);
}
