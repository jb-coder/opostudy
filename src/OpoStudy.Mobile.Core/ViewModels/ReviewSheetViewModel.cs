using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.ReviewSheets;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A BOE link of a review sheet.</summary>
public sealed record ReviewSheetSourceItem(string Url, string Text)
{
    public string Description => $"{Text}, enlace externo";
}

/// <summary>A review sheet: its tables as cards. It reads the local copy, never the network.</summary>
public sealed partial class ReviewSheetViewModel(
    IOfflineContentStore offlineContent,
    INavigationService navigation,
    IDialogService dialogs,
    IExternalLinkOpener linkOpener,
    IScreenReaderAnnouncer announcer,
    ILogger<ReviewSheetViewModel> logger) : ViewModelBase(announcer), IQueryReceiver
{
    private Guid _examId;

    private Guid _sheetId;

    public ObservableCollection<ReviewSheetSectionItem> Sections { get; } = [];

    public ObservableCollection<ReviewSheetSourceItem> Sources { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VerifiedText { get; set; } = string.Empty;

    /// <summary>The sheet is not in the local copy (e.g. it was removed in the last download).</summary>
    [ObservableProperty]
    public partial bool NotFound { get; set; }

    /// <summary>Shown when the sheet is not in the local copy.</summary>
    public string NotFoundText { get; private set; } = string.Empty;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } examId)
        {
            _examId = examId;
        }

        if (QueryValues.ReadGuid(query, QueryKeys.ReviewSheetId) is { } sheetId)
        {
            _sheetId = sheetId;
        }
    }

    public override Task OnAppearingAsync() => LoadCommand.ExecuteAsync(null);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (_examId == Guid.Empty || _sheetId == Guid.Empty)
        {
            ErrorMessage = ReviewSheetTexts.MissingSheet;
            return;
        }

        try
        {
            var content = await offlineContent.GetAsync(_examId, cancellationToken);
            var sheet = content?.ReviewSheets?.FirstOrDefault(s => s.Id == _sheetId);
            Sections.Clear();
            Sources.Clear();
            NotFound = sheet is null;
            if (sheet is null)
            {
                Title = string.Empty;
                VerifiedText = string.Empty;
                NotFoundText = ReviewSheetTexts.SheetNotFound;
                OnPropertyChanged(nameof(NotFoundText));
                Announce(ReviewSheetTexts.SheetNotFound);
                return;
            }

            Title = sheet.Title;
            VerifiedText = ReviewSheetTexts.Verified(sheet.SourceVerifiedOn);
            for (var i = 0; i < sheet.Sources.Count; i++)
            {
                var label = ReviewSheetTexts.SourceLabel(SourceLinkTexts.Label(sheet.Sources[i]), i + 1, sheet.Sources.Count);
                Sources.Add(new ReviewSheetSourceItem(sheet.Sources[i], label));
            }

            foreach (var section in sheet.Sections)
            {
                Sections.Add(ReviewSheetSectionItem.From(section));
            }
        }
        catch (OperationCanceledException)
        {
            // The page went away before the sheet was read.
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ReviewSheetTexts.LoadFailed;
        }
    }

    /// <summary>Goes back to the list of sheets (used when the sheet no longer exists).</summary>
    [RelayCommand]
    private Task GoBackAsync() => navigation.GoToAsync(Routes.Back);

    /// <summary>Opens a BOE link in the system browser. Only allowed https links are opened.</summary>
    [RelayCommand]
    private async Task OpenSourceAsync(string? url)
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
            LogOpenSourceFailed(ex, ex.GetType().FullName);
            await dialogs.AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read a review sheet ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open a source link of a review sheet ({ExceptionType})")]
    private partial void LogOpenSourceFailed(Exception exception, string? exceptionType);
}
