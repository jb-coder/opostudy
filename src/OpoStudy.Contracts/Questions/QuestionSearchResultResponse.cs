namespace OpoStudy.Contracts.Questions;

/// <summary>A question that matched a search, with its topic, options (by order, the correct one flagged) and explanation.</summary>
public sealed record QuestionSearchResultResponse(
    Guid QuestionId,
    Guid TopicId,
    int TopicNumber,
    string TopicTitle,
    string Statement,
    IReadOnlyList<QuestionSearchOptionResponse> Options,
    string? Explanation,
    string? LegalReference,
    string? SourceUrl);
