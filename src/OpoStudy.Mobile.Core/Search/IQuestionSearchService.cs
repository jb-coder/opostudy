using OpoStudy.Contracts.Questions;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>The results of a search and whether they come from the offline copy.</summary>
public sealed record QuestionSearchResult(QuestionSearchResponse Response, bool IsOffline);

/// <summary>Searches questions on the server and, without connection, in the offline copy.</summary>
public interface IQuestionSearchService
{
    /// <summary>
    /// Online: sends the pending notes and asks the server; if that fails for connectivity (or there is no connection) it searches the copy.
    /// Throws <see cref="QuestionSearchException"/> when the copy is needed and missing; API errors (400, 404) propagate.
    /// </summary>
    Task<QuestionSearchResult> SearchAsync(Guid examId, string text, CancellationToken cancellationToken = default);
}
