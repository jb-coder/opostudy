namespace OpoStudy.Contracts.Questions;

/// <summary>An answer option of a search result.</summary>
public sealed record QuestionSearchOptionResponse(Guid Id, string Text, bool IsCorrect);
