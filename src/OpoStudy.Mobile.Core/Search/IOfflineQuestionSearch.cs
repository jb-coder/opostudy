using OpoStudy.Contracts.Questions;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>Searches the questions of the offline copy of an exam, in memory.</summary>
public interface IOfflineQuestionSearch
{
    /// <summary>
    /// Questions whose statement, options, explanation or local note contain every word of <paramref name="text"/> as a prefix
    /// (no accents, no case, no stemming). <c>null</c> when the exam has no offline copy.
    /// </summary>
    Task<QuestionSearchResponse?> SearchAsync(Guid examId, string text, CancellationToken cancellationToken = default);
}
