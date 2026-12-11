using System.Net;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;

using Refit;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Status of a grading: polls the server while the page is visible until it is completed or failed.</summary>
public sealed partial class GradingViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IDialogService dialogs,
    IPracticalCaseDraftStore drafts,
    IPracticalCaseClockStore clocks,
    TimeProvider timeProvider,
    IScreenReaderAnnouncer announcer,
    ILogger<GradingViewModel> logger) : ViewModelBase(announcer), IQueryReceiver
{
    /// <summary>Wait before the second query.</summary>
    internal static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(3);

    internal static readonly TimeSpan FastInterval = TimeSpan.FromSeconds(5);

    internal static readonly TimeSpan SlowInterval = TimeSpan.FromSeconds(15);

    /// <summary>The fast interval is used during this time after the page appeared.</summary>
    internal static readonly TimeSpan FastPhase = TimeSpan.FromMinutes(3);

    private Guid _gradingId;

    private GradingResponse? _grading;

    /// <summary>The grading ended (or does not exist): nothing left to poll.</summary>
    private bool _finished;

    /// <summary>A polling session is starting or running; set synchronously so a second appearing cannot start another one.</summary>
    private bool _loopActive;

    private CancellationToken _loopToken;

    public bool IsInProgress { get; private set; } = true;

    [ObservableProperty]
    public partial string CaseTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SubmittedText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ScoreText { get; set; }

    /// <summary>"Tiempo empleado: 1 h 12 min de 90 min"; <c>null</c> when the time was not reported.</summary>
    [ObservableProperty]
    public partial string? TimeSpentText { get; set; }

    /// <summary>"Antes: 14,5 / 25 · Ahora: 18 / 25 (+3,5)"; <c>null</c> without a comparable previous grading.</summary>
    [ObservableProperty]
    public partial string? ComparisonText { get; set; }

    /// <summary>General comment of the corrector.</summary>
    [ObservableProperty]
    public partial string? FeedbackText { get; set; }

    /// <summary>"+74 XP"; <c>null</c> when the grading has no recorded progress.</summary>
    [ObservableProperty]
    public partial string? XpText { get; set; }

    [ObservableProperty]
    public partial bool MetDailyGoal { get; set; }

    /// <summary>The parts of a completed grading, in order.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<GradingPartItem> Parts { get; set; } = [];

    /// <summary>Shown while the server cannot be reached; the polling keeps trying.</summary>
    [ObservableProperty]
    public partial string? ConnectionNotice { get; set; }

    [ObservableProperty]
    public partial bool IsCompleted { get; set; }

    [ObservableProperty]
    public partial bool IsFailed { get; set; }

    /// <summary>Score over the maximum, from 0 to 1 (for the ring); 0 until the grading is completed.</summary>
    public double ScoreProgress =>
        _grading is { Status: GradingStatus.Completed, MaxPoints: > 0 } grading
            ? Math.Clamp((double)(grading.Score ?? 0) / grading.MaxPoints, 0d, 1d)
            : 0d;

    public bool HasFeedback => !string.IsNullOrWhiteSpace(FeedbackText);

    public bool HasComparison => !string.IsNullOrEmpty(ComparisonText);

    public bool HasXp => !string.IsNullOrEmpty(XpText);

    public bool HasScore => !string.IsNullOrEmpty(ScoreText);

    public bool HasTimeSpent => !string.IsNullOrEmpty(TimeSpentText);

    public bool HasConnectionNotice => !string.IsNullOrEmpty(ConnectionNotice);

    public bool ShowInProgressHint => IsInProgress && _grading is not null;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.GradingId) is { } id)
        {
            _gradingId = id;
        }
    }

    public override async Task OnAppearingAsync()
    {
        if (_gradingId == Guid.Empty || _finished)
        {
            return;
        }

        // A single loop at a time: a second appearing without disappearing in between does nothing.
        if (_loopActive && !_loopToken.IsCancellationRequested)
        {
            return;
        }

        var token = PageToken;
        _loopToken = token;
        _loopActive = true;
        var handedOver = false;
        try
        {
            var started = timeProvider.GetTimestamp();
            var first = await PollOnceAsync(alertOnFinish: false, token);
            if (first == PollResult.Stop || token.IsCancellationRequested)
            {
                return;
            }

            _ = RunLoopAsync(first, started, token);
            handedOver = true;
        }
        finally
        {
            if (!handedOver)
            {
                EndLoop(token);
            }
        }
    }

    private void EndLoop(CancellationToken token)
    {
        if (_loopToken == token)
        {
            _loopActive = false;
        }
    }

    private async Task RunLoopAsync(PollResult previous, long started, CancellationToken token)
    {
        var delay = previous == PollResult.Transient ? SlowInterval : FirstDelay;
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(delay, timeProvider, token);
                var result = await PollOnceAsync(alertOnFinish: true, token);
                if (result == PollResult.Stop)
                {
                    return;
                }

                delay = result == PollResult.Transient || timeProvider.GetElapsedTime(started) >= FastPhase
                    ? SlowInterval
                    : FastInterval;
            }
        }
        catch (OperationCanceledException)
        {
            // The page went away.
        }
        catch (Exception ex)
        {
            // The loop runs unobserved: it must never fail silently.
            LogPollingFailed(ex, ex.GetType().FullName);
        }
        finally
        {
            EndLoop(token);
        }
    }

    private async Task<PollResult> PollOnceAsync(bool alertOnFinish, CancellationToken token)
    {
        GradingResponse grading;
        try
        {
            grading = await api.GetGradingAsync(_gradingId, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return PollResult.Stop;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
        {
            // Not found or not allowed: there is nothing to wait for.
            LogPollFailed(ex, ex.GetType().FullName);
            _finished = true;
            ConnectionNotice = null;
            ErrorMessage = ApiErrorMessages.From(ex);
            return PollResult.Stop;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            // The expired session is handled elsewhere (sign-in again); just stop asking.
            LogPollFailed(ex, ex.GetType().FullName);
            _finished = true;
            ConnectionNotice = null;
            return PollResult.Stop;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
        {
            // No connection, timeout, 5xx or other transient 4xx (408, 429...): keep trying, but slowly.
            LogPollFailed(ex, ex.GetType().FullName);
            ConnectionNotice = PracticalCaseTexts.PollOffline;
            return PollResult.Transient;
        }

        if (token.IsCancellationRequested)
        {
            return PollResult.Stop;
        }

        ConnectionNotice = null;
        ErrorMessage = null;
        Apply(grading);
        if (grading.Status is not (GradingStatus.Completed or GradingStatus.Failed))
        {
            return PollResult.Continue;
        }

        _finished = true;
        if (alertOnFinish)
        {
            await AlertFinishedAsync(grading);
        }

        return PollResult.Stop;
    }

    private void Apply(GradingResponse grading)
    {
        var previousStatus = _grading?.Status;
        _grading = grading;
        CaseTitle = grading.CaseTitle;
        SubmittedText = PracticalCaseTexts.Submitted(grading.SubmittedAt);
        IsCompleted = grading.Status == GradingStatus.Completed;
        IsFailed = grading.Status == GradingStatus.Failed;
        IsInProgress = !IsCompleted && !IsFailed;
        OnPropertyChanged(nameof(IsInProgress));
        OnPropertyChanged(nameof(ShowInProgressHint));
        OnPropertyChanged(nameof(ScoreProgress));

        ScoreText = IsCompleted ? PracticalCaseTexts.Score(grading.Score, grading.MaxPoints) : null;
        TimeSpentText = IsCompleted && grading.TimeSpentSeconds is { } seconds
            ? PracticalCaseTexts.TimeSpentLine(TimeSpan.FromSeconds(seconds), grading.EstimatedMinutes)
            : null;
        FeedbackText = IsCompleted ? grading.Feedback : null;
        ComparisonText = IsCompleted && grading.Previous is { } previous
            ? PracticalCaseTexts.Comparison(previous.Score, previous.MaxPoints, grading.Score, grading.MaxPoints)
            : null;

        // A retry that does not beat the best score gives no XP for the score: say why instead of "+0 XP" (a goal bonus still shows as XP).
        XpText = IsCompleted && grading.XpEarned is { } xp
            ? xp == 0 && grading.Previous is not null ? PracticalCaseTexts.NoXpForScore : PracticalCaseTexts.Xp(xp)
            : null;
        MetDailyGoal = IsCompleted && grading.MetDailyGoal;
        Parts = IsCompleted ? [.. grading.Answers.OrderBy(a => a.Order).Select(a => new GradingPartItem(a))] : [];
        StatusText = grading.Status switch
        {
            GradingStatus.Completed => PracticalCaseTexts.StatusCompleted,
            GradingStatus.Failed => PracticalCaseTexts.Failure(grading.FailureCode),
            GradingStatus.Processing => PracticalCaseTexts.StatusProcessing,
            _ when grading.Attempts > 0 && grading.Status == GradingStatus.Pending => PracticalCaseTexts.StatusRetrying,
            _ when grading.Status == GradingStatus.Pending => PracticalCaseTexts.StatusQueued,
            // Unknown status: treated as in progress.
            _ => PracticalCaseTexts.StatusProcessing,
        };
        RecoverAnswersCommand.NotifyCanExecuteChanged();
        RetryCommand.NotifyCanExecuteChanged();

        // Only a change seen while the page is open is announced, not the status of a grading that was already finished.
        if (previousStatus is { } before && before != grading.Status && grading.Status is GradingStatus.Completed or GradingStatus.Failed)
        {
            Announce(StatusText);
        }
    }

    private Task AlertFinishedAsync(GradingResponse grading) =>
        grading.Status == GradingStatus.Completed
            ? dialogs.AlertAsync("Corrección lista", PracticalCaseTexts.ScoreAlert(grading.Score, grading.MaxPoints, grading.XpEarned))
            : dialogs.AlertAsync("No se ha podido corregir", PracticalCaseTexts.Failure(grading.FailureCode));

    partial void OnFeedbackTextChanged(string? value) => OnPropertyChanged(nameof(HasFeedback));

    partial void OnComparisonTextChanged(string? value) => OnPropertyChanged(nameof(HasComparison));

    partial void OnXpTextChanged(string? value) => OnPropertyChanged(nameof(HasXp));

    partial void OnScoreTextChanged(string? value) => OnPropertyChanged(nameof(HasScore));

    partial void OnTimeSpentTextChanged(string? value) => OnPropertyChanged(nameof(HasTimeSpent));

    partial void OnConnectionNoticeChanged(string? value) => OnPropertyChanged(nameof(HasConnectionNotice));

    [RelayCommand]
    private Task GoBackAsync() => navigation.GoToAsync(Routes.Back);

    /// <summary>
    /// «Empezar de cero»: opens the editor of the same case, on top of this page, with no draft and the clock at zero.
    /// A stored draft with text (for example, from an unsent «Reintentar») is only discarded after confirmation.
    /// </summary>
    [RelayCommand]
    private async Task RepeatCaseAsync()
    {
        if (_grading is not { } grading)
        {
            return;
        }

        if (drafts.Find(grading.PracticalCaseId) is { } existing
            && existing.Answers.Any(a => !string.IsNullOrWhiteSpace(a)))
        {
            if (!await dialogs.ConfirmAsync(
                PracticalCaseTexts.StartOverTitle,
                PracticalCaseTexts.StartOverMessage,
                PracticalCaseTexts.StartOverAccept,
                PracticalCaseTexts.StartOverCancel))
            {
                return;
            }
        }

        drafts.Delete(grading.PracticalCaseId);
        clocks.Delete(grading.PracticalCaseId);
        await navigation.GoToAsync(Routes.PracticalCase, new Dictionary<string, object> { [QueryKeys.PracticalCaseId] = grading.PracticalCaseId });
    }

    private bool CanRecoverAnswers() => IsFailed && _grading is { Answers.Count: > 0 };

    /// <summary>Puts the answers of a failed grading back in the editor as a draft, so nothing has to be written again.</summary>
    [RelayCommand(CanExecute = nameof(CanRecoverAnswers))]
    private async Task RecoverAnswersAsync()
    {
        if (_grading is not { } grading)
        {
            return;
        }

        drafts.Save(
            grading.PracticalCaseId,
            new PracticalCaseDraft([.. grading.Answers.OrderBy(a => a.Order).Select(a => a.Text)], timeProvider.GetUtcNow()));

        // Replaces this page so "Back" from the editor goes to the list.
        await navigation.GoToAsync(
            "../" + Routes.PracticalCase,
            new Dictionary<string, object> { [QueryKeys.PracticalCaseId] = grading.PracticalCaseId });
    }

    private bool CanRetry() => IsCompleted && _grading is { Answers.Count: > 0 };

    /// <summary>
    /// Second attempt (spec 0073): puts the answers of this completed grading in the editor as a draft and restarts the clock.
    /// If another draft with text is stored, it asks before replacing it.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRetry))]
    private async Task RetryAsync()
    {
        if (_grading is not { } grading)
        {
            return;
        }

        var answers = grading.Answers.OrderBy(a => a.Order).Select(a => a.Text).ToArray();
        if (drafts.Find(grading.PracticalCaseId) is { } existing
            && existing.Answers.Any(a => !string.IsNullOrWhiteSpace(a))
            && !SameAnswers(existing.Answers, answers)
            && !await dialogs.ConfirmAsync(
                PracticalCaseTexts.RetryReplaceTitle,
                PracticalCaseTexts.RetryReplaceMessage,
                PracticalCaseTexts.RetryReplaceAccept,
                PracticalCaseTexts.RetryReplaceCancel))
        {
            return;
        }

        drafts.Save(grading.PracticalCaseId, new PracticalCaseDraft(answers, timeProvider.GetUtcNow()));

        // The time starts from zero, like after "Recuperar mis respuestas".
        clocks.Delete(grading.PracticalCaseId);
        await navigation.GoToAsync(
            "../" + Routes.PracticalCase,
            new Dictionary<string, object> { [QueryKeys.PracticalCaseId] = grading.PracticalCaseId });
    }

    // The same normalization as the server (trim and \r\n to \n, ordinal), only to decide whether to ask before replacing.
    private static bool SameAnswers(IReadOnlyList<string> a, string[] b) =>
        a.Count == b.Length && a.Zip(b).All(pair => Normalize(pair.First) == Normalize(pair.Second));

    private static string Normalize(string? text) => (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Trim();

    private enum PollResult
    {
        Continue,
        Transient,
        Stop,
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not query the grading ({ExceptionType})")]
    private partial void LogPollFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Error, Message = "The grading polling stopped unexpectedly ({ExceptionType})")]
    private partial void LogPollingFailed(Exception exception, string? exceptionType);
}