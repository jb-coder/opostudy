namespace OpoStudy.Contracts.OfficialExams;

/// <summary>A part of an official exam. <paramref name="PenaltyDivisor"/> 0 means wrong answers do not subtract; <c>n</c> means each one subtracts 1/<c>n</c> of a correct answer.</summary>
public sealed record OfficialExamPartResponse(
    int Number,
    string Title,
    int OrdinaryCount,
    decimal MaxScore,
    decimal? PassScore,
    int PenaltyDivisor);
