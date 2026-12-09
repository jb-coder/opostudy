using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.StudyPlans;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Screen to set, change or remove the exam date of the selected exam. Online only.</summary>
public sealed partial class ExamDateViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IDialogService dialogs,
    TimeProvider time,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    ILogger<ExamDateViewModel> logger) : OfflineAwareViewModel(offlineState, announcer), IQueryReceiver
{
    private const string MissingExamMessage = "No se ha podido abrir la oposición. Vuelve atrás e inténtalo de nuevo.";

    private Guid _examId;

    private DateOnly? _savedDate;

    /// <summary>Today in the user's time zone as the server sees it; null falls back to the device date.</summary>
    private DateOnly? _serverToday;

    [ObservableProperty]
    public partial string ExamName { get; set; } = string.Empty;

    /// <summary>Whether the exam already has a date: only then the remove button shows.</summary>
    [ObservableProperty]
    public partial bool HasSavedDate { get; set; }

    /// <summary>Date held by the picker.</summary>
    [ObservableProperty]
    public partial DateTime Date { get; set; }

    /// <summary>First date the picker allows: today (the server's when it was passed, otherwise the device's).</summary>
    public DateTime MinimumDate => _serverToday?.ToDateTime(TimeOnly.MinValue) ?? time.GetLocalNow().Date;

    /// <summary>Last date the picker allows: today plus the server limit.</summary>
    public DateTime MaximumDate => MinimumDate.AddDays(StudyPlanTexts.MaxDaysAhead);

    private bool CanChange => IsNotBusy && !OfflineState.IsOffline;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } id)
        {
            _examId = id;
        }

        if (query.TryGetValue(QueryKeys.ExamName, out var name) && name is string examName)
        {
            ExamName = examName;
        }

        _savedDate = ReadDate(query, QueryKeys.ExamDate);
        _serverToday = ReadDate(query, QueryKeys.Today);
        HasSavedDate = _savedDate is not null;
        Date = DefaultDate();
        RemoveDateCommand.NotifyCanExecuteChanged();
    }

    private static DateOnly? ReadDate(IReadOnlyDictionary<string, object> query, string key) =>
        query.TryGetValue(key, out var value)
            ? value switch
            {
                DateOnly only => only,
                string text when DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
                _ => null,
            }
            : null;

    public override Task OnAppearingAsync()
    {
        ListenToOfflineState();
        return Task.CompletedTask;
    }

    protected override void RaiseOfflineChanged()
    {
        base.RaiseOfflineChanged();
        SaveCommand.NotifyCanExecuteChanged();
        RemoveDateCommand.NotifyCanExecuteChanged();
    }

    protected override void OnBusyChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        RemoveDateCommand.NotifyCanExecuteChanged();
    }

    /// <summary>The saved date (even if it already passed, so it can be changed) or today plus the default days, within the picker limits.</summary>
    private DateTime DefaultDate()
    {
        var wanted = _savedDate is { } saved
            ? saved.ToDateTime(TimeOnly.MinValue)
            : MinimumDate.AddDays(StudyPlanTexts.DefaultDaysAhead);
        return wanted < MinimumDate ? MinimumDate : wanted > MaximumDate ? MaximumDate : wanted;
    }

    [RelayCommand(CanExecute = nameof(CanChange))]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (_examId == Guid.Empty)
        {
            ErrorMessage = MissingExamMessage;
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await api.UpdateExamDateAsync(_examId, new UpdateExamDateRequest(DateOnly.FromDateTime(Date)), cancellationToken);
            OfflineState.ReportSuccess();
            await navigation.GoToAsync(Routes.Back);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSaveFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRemove => CanChange && HasSavedDate;

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private async Task RemoveDateAsync(CancellationToken cancellationToken)
    {
        if (_examId == Guid.Empty)
        {
            ErrorMessage = MissingExamMessage;
            return;
        }

        var confirmed = await dialogs.ConfirmAsync(
            StudyPlanTexts.RemoveTitle,
            StudyPlanTexts.RemoveMessage,
            StudyPlanTexts.RemoveConfirm,
            StudyPlanTexts.Cancel);
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await api.DeleteExamDateAsync(_examId, cancellationToken);
            OfflineState.ReportSuccess();
            await navigation.GoToAsync(Routes.Back);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogRemoveFailed(ex, ex.GetType().FullName);
            ReportIfConnectivity(ex, cancellationToken);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnHasSavedDateChanged(bool value) => RemoveDateCommand.NotifyCanExecuteChanged();

    private void ReportIfConnectivity(Exception exception, CancellationToken cancellationToken)
    {
        if (ConnectivityErrors.IsConnectivityError(exception, cancellationToken))
        {
            OfflineState.ReportConnectivityFailure();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save the exam date ({ExceptionType})")]
    private partial void LogSaveFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not remove the exam date ({ExceptionType})")]
    private partial void LogRemoveFailed(Exception exception, string? exceptionType);
}
