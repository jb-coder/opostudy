namespace OpoStudy.Contracts.Quizzes;

/// <summary>Questions of a topic the user currently has wrong; <paramref name="Count"/> equals the number of ids.</summary>
public sealed record TopicMistakeCountResponse(Guid TopicId, int Count, IReadOnlyList<Guid> QuestionIds);
