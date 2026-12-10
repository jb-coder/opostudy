namespace OpoStudy.Contracts.Quizzes;

/// <summary>An answer given offline, with the time the user gave it according to the device.</summary>
/// <param name="Confidence">Optional: <c>Sure</c> or <c>Unsure</c> (case-insensitive).</param>
/// <param name="TimeSpentMs">Optional: milliseconds the user took to answer. Not negative; above 5 minutes it is discarded.</param>
public sealed record SyncAnswerRequest(Guid QuestionId, Guid OptionId, DateTimeOffset AnsweredAt, string? Confidence = null, int? TimeSpentMs = null);
