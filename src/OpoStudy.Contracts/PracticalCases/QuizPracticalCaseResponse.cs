namespace OpoStudy.Contracts.PracticalCases;

public sealed record QuizPracticalCaseResponse(Guid Id, string Title, string Statement, int EstimatedMinutes = 0);