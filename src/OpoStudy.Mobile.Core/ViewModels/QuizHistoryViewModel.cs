using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.QuizHistory;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A quiz of the history. The status is text, never only colour.</summary>
public sealed record QuizHistoryItem(QuizSummaryResponse Quiz)
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-ES");

    public Guid Id => Quiz.Id;

    public string Title => QuizTitles.For(Quiz);

    public string DateText => Quiz.StartedAt.ToLocalTime().ToString("d MMM yyyy", Culture);

    public string ScoreText => QuizTitles.ScoreText(Quiz.CorrectCount, Quiz.IncorrectCount);

    public bool IsFinished => Quiz.FinishedAt is not null;

    public string StatusText => IsFinished
        ? QuizHistoryTexts.Finished
        : QuizHistoryTexts.InProgress(Quiz.CorrectCount + Quiz.IncorrectCount, Quiz.QuestionCount);

    /// <summary>Date, score and status joined with " · ": the detail line of the row.</summary>
    public string DetailText => $"{DateText} · {ScoreText} · {StatusText}";
}

/// <summary>History of the quizzes the user has started (newest first), paginated.</summary>
public sealed partial class QuizHistoryViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IAuthService auth,
    ISelectedExamStore selectedExams,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    ILogger<QuizHistoryViewModel> logger) : OfflineAwareViewModel(offlineState, announcer)
{
    internal const int PageSize = 20;

    public ObservableCollection<QuizHistoryItem> Items { get; } = [];

    // Quizzes received from the server so far: the next skip. Items.Count falls behind it when duplicates are dropped.
    private int _loadedCount;

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    /// <summary>There is no connection: the history is not loaded and the "need connection" state is shown.</summary>
    [ObservableProperty]
    public partial bool NeedsConnection { get; set; }

    /// <summary>The last page was full, so there may be more.</summary>
    [ObservableProperty]
    public partial bool CanLoadMore { get; set; }

    public override async Task OnAppearingAsync()
    {
        ListenToOfflineState();

        // Reloaded every time: a quiz resumed from the history changes while the user is elsewhere.
        if (OfflineState.IsOffline)
        {
            ShowNeedsConnection();
            return;
        }

        if (RefreshCommand.CanExecute(null))
        {
            await RefreshCommand.ExecuteAsync(null);
        }
    }

    protected override void OnBusyChanged()
    {
        RefreshCommand.NotifyCanExecuteChanged();
        LoadMoreCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (OfflineState.IsOffline)
        {
            ShowNeedsConnection();
            return;
        }

        IsBusy = true;
        try
        {
            var page = await api.GetQuizzesAsync(0, PageSize, startedOnly: true, cancellationToken);
            NeedsConnection = false;
            Items.Clear();
            _loadedCount = page.Count;
            Append(page);
        }
        catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ShowNeedsConnection();
        }
        catch (OperationCanceledException)
        {
            // The page went away before the data arrived.
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            IsEmpty = false;
            NeedsConnection = false;
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task LoadMoreAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (OfflineState.IsOffline)
        {
            // What is already loaded stays on screen.
            ErrorMessage = QuizHistoryTexts.NeedsConnection;
            return;
        }

        IsBusy = true;
        try
        {
            var page = await api.GetQuizzesAsync(_loadedCount, PageSize, startedOnly: true, cancellationToken);
            _loadedCount += page.Count;

            // A quiz started between pages shifts the offset: ids already shown are skipped.
            var known = Items.Select(i => i.Id).ToHashSet();
            Append([.. page.Where(q => !known.Contains(q.Id))]);
            CanLoadMore = page.Count >= PageSize;
        }
        catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = QuizHistoryTexts.NeedsConnection;
        }
        catch (OperationCanceledException)
        {
            // The page went away before the data arrived.
        }
        catch (Exception ex)
        {
            // What is already loaded stays on screen.
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task OpenAsync(QuizHistoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return navigation.GoToAsync(Routes.Quiz, new Dictionary<string, object> { [QueryKeys.QuizId] = item.Id });
    }

    /// <summary>Empty state: opens the topics of the selected exam to make a first quiz (the exams list if none is selected).</summary>
    [RelayCommand]
    private Task StartQuizAsync()
    {
        if (auth.UserId is { } userId && selectedExams.Find(userId) is { } selected)
        {
            return navigation.GoToAsync(
                Routes.Topics,
                new Dictionary<string, object> { [QueryKeys.ExamId] = selected.ExamId, [QueryKeys.ExamName] = selected.ExamName });
        }

        return navigation.GoToAsync(Routes.Exams);
    }

    private void Append(IReadOnlyList<QuizSummaryResponse> page)
    {
        foreach (var quiz in page)
        {
            Items.Add(new QuizHistoryItem(quiz));
        }

        CanLoadMore = page.Count >= PageSize;
        IsEmpty = Items.Count == 0;
        if (IsEmpty)
        {
            Announce(QuizHistoryTexts.Empty);
        }
    }

    private void ShowNeedsConnection()
    {
        Items.Clear();
        _loadedCount = 0;
        IsEmpty = false;
        CanLoadMore = false;
        NeedsConnection = true;
        Announce(QuizHistoryTexts.NeedsConnection);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the quiz history ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);
}
