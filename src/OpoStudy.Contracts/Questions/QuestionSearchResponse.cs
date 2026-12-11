namespace OpoStudy.Contracts.Questions;

/// <summary>Results of a question search, most relevant first. <paramref name="HasMore"/> is true when more questions matched than the ones returned.</summary>
public sealed record QuestionSearchResponse(IReadOnlyList<QuestionSearchResultResponse> Results, bool HasMore);
