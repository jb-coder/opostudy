namespace OpoStudy.Contracts.OfficialExams;

/// <summary>The best submitted attempt of the user in an official exam.</summary>
public sealed record OfficialExamBestAttemptResponse(Guid AttemptId, decimal Score, bool Passed, DateTimeOffset FinishedAt);
