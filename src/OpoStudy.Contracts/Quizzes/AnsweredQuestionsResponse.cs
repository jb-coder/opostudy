namespace OpoStudy.Contracts.Quizzes;

/// <summary>Ids of the active questions of an exam the current user has already answered, in any quiz.</summary>
public sealed record AnsweredQuestionsResponse(IReadOnlyList<Guid> QuestionIds);
