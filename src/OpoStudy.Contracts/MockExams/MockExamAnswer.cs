namespace OpoStudy.Contracts.MockExams;

/// <summary>The option chosen for a question. Questions left blank are not sent.</summary>
/// <param name="Confidence">Optional: <c>Sure</c> or <c>Unsure</c> (case-insensitive).</param>
/// <param name="TimeSpentMs">Optional: milliseconds spent on the question. Not negative; above 5 minutes it is discarded.</param>
public sealed record MockExamAnswer(Guid QuestionId, Guid OptionId, string? Confidence = null, int? TimeSpentMs = null);
