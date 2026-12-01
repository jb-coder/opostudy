namespace OpoStudy.Contracts.PracticalCases;

/// <summary>The practical case a test belongs to, with the common statement the questions refer to.</summary>
public sealed record QuizPracticalCaseResponse(Guid Id, string Title, string Statement);
