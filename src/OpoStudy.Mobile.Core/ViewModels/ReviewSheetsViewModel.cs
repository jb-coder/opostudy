using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Offline;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.ReviewSheets;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A review sheet as shown in the list.</summary>
public sealed record ReviewSheetListItem(Guid Id, string Title, int SectionCount)
{
    public string Details => ReviewSheetTexts.SectionCount(SectionCount);
}

/// <summary>The sheets of a topic, under the header "Tema N".</summary>
public sealed class ReviewSheetGroup(int topicNumber, IEnumerable<ReviewSheetListItem> items) : List<ReviewSheetListItem>(items)
{
    public int TopicNumber { get; } = topicNumber;

    public string Title => ReviewSheetTexts.TopicHeader(TopicNumber);
}

/// <summary>List of the review sheets of an exam, grouped by topic. It reads the local copy, so it works without a connection.</summary>
public sealed partial class ReviewSheetsViewModel(
    IOfflineContentStore offlineContent,
    INavigationService navigation,
    OfflineState offlineState,
    IScreenReaderAnnouncer announcer,
    ILogger<ReviewSheetsViewModel> logger) : OfflineAwareViewModel(offlineState, announcer), IQueryReceiver
{
    private Guid _examId;

    public ObservableCollection<ReviewSheetGroup> Groups { get; } = [];

    [ObservableProperty]
    public partial string ExamName { get; set; } = string.Empty;

    /// <summary>The local copy has no sheets.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    /// <summary>There is no local copy and no connection to download it.</summary>
    [ObservableProperty]
    public partial bool NeedsConnection { get; set; }

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } id)
        {
            _examId = id;
        }

        if (query.TryGetValue(QueryKeys.ExamName, out var name) && name is string examName)
        {
            ExamName = examName;
        }
    }

    public override async Task OnAppearingAsync()
    {
        ListenToOfflineState();
        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    protected override void OnBusyChanged() => LoadCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (_examId == Guid.Empty)
        {
            ErrorMessage = ReviewSheetTexts.MissingSheet;
            return;
        }

        IsBusy = true;
        try
        {
            if (!OfflineState.IsOffline)
            {
                // A 304 when nothing changed; connectivity errors are ignored by the store.
                await offlineContent.RefreshAsync(_examId, cancellationToken);
            }

            Rebuild(await offlineContent.GetAsync(_examId, cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // The page went away before the sheets were read.
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ReviewSheetTexts.LoadFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task OpenSheetAsync(ReviewSheetListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return navigation.GoToAsync(
            Routes.ReviewSheet,
            new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ReviewSheetId] = item.Id });
    }

    private void Rebuild(OfflineContentResponse? content)
    {
        Groups.Clear();
        NeedsConnection = content is null;
        // A copy stored by an older version of the app has no sheets (null) until the next download.
        var sheets = content?.ReviewSheets ?? [];
        IsEmpty = content is not null && sheets.Count == 0;
        if (content is null)
        {
            Announce(ReviewSheetTexts.NeedsConnection);
            return;
        }

        if (IsEmpty)
        {
            Announce(ReviewSheetTexts.NoSheets);
            return;
        }

        foreach (var topic in sheets.GroupBy(s => s.TopicNumber).OrderBy(g => g.Key))
        {
            Groups.Add(new ReviewSheetGroup(
                topic.Key,
                topic.OrderBy(s => s.Title, StringComparer.Ordinal).Select(s => new ReviewSheetListItem(s.Id, s.Title, s.Sections.Count))));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the review sheets ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);
}
