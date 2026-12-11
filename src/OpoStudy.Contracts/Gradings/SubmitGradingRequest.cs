namespace OpoStudy.Contracts.Gradings;

/// <summary>The answers to the parts of a case. <c>TimeSpentSeconds</c> is the optional time spent on it (not negative; above 24 h it is discarded).</summary>
public sealed record SubmitGradingRequest(IReadOnlyList<string> Answers, int? TimeSpentSeconds = null);
