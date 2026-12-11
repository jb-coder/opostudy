namespace OpoStudy.Contracts.PracticalCases;

/// <summary>The practical case a test belongs to, with the common statement the questions refer to and its estimated minutes (0 when unknown).</summary>
public sealed record QuizPracticalCaseResponse(Guid Id, string Title, string Statement, int EstimatedMinutes = 0);
