using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>Server search with the offline copy as fallback. It never logs the searched text.</summary>
public sealed partial class QuestionSearchService(
    IOpoStudyApi api,
    IOfflineQuestionSearch offlineSearch,
    IQuestionNoteSync noteSync,
    OfflineState offlineState,
    ILogger<QuestionSearchService> logger) : IQuestionSearchService
{
    public async Task<QuestionSearchResult> SearchAsync(Guid examId, string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!offlineState.IsOffline)
        {
            await FlushNotesAsync(cancellationToken);
            try
            {
                var response = await api.SearchQuestionsAsync(examId, text, cancellationToken);
                offlineState.ReportSuccess();
                return new QuestionSearchResult(response, IsOffline: false);
            }
            catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
            {
                LogSearchFailed(ex, ex.GetType().FullName);
                offlineState.ReportConnectivityFailure();
            }
        }

        var local = await offlineSearch.SearchAsync(examId, text, cancellationToken)
            ?? throw new QuestionSearchException();
        return new QuestionSearchResult(local, IsOffline: true);
    }

    /// <summary>Sends the pending notes so a note just written counts; a failure does not stop the search.</summary>
    private async Task FlushNotesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await noteSync.FlushAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFlushFailed(ex, ex.GetType().FullName);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The online search failed, using the offline copy ({ExceptionType})")]
    private partial void LogSearchFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send the notes before the search ({ExceptionType})")]
    private partial void LogFlushFailed(Exception exception, string? exceptionType);
}
