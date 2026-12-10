namespace OpoStudy.Contracts.Quizzes;

/// <summary>Answers a question of a quiz with one of its options.</summary>
/// <param name="Confidence">Optional: <c>Sure</c> or <c>Unsure</c> (case-insensitive).</param>
public sealed record SubmitAnswerRequest(Guid QuestionId, Guid OptionId, string? Confidence = null);