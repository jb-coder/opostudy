namespace OpoStudy.Contracts.OfficialExams;

/// <summary>Result of one part: <c>ValuePerCorrect × (CorrectCount − IncorrectCount / PenaltyDivisor)</c>, counting only the evaluable questions.</summary>
public sealed record OfficialExamPartResultResponse(
    int Number,
    string Title,
    int EvaluableCount,
    int CorrectCount,
    int IncorrectCount,
    int BlankCount,
    decimal ValuePerCorrect,
    int PenaltyDivisor,
    decimal Score,
    decimal MaxScore,
    decimal? PassScore,
    bool Passed);
