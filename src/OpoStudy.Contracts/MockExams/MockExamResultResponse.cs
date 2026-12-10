namespace OpoStudy.Contracts.MockExams;

/// <summary>Result of a submitted mock exam: score, counts and correction of every question.</summary>
/// <param name="UnsureCorrectCount">Correct answers marked "Unsure".</param>
/// <param name="UnsureIncorrectCount">Incorrect answers marked "Unsure".</param>
/// <param name="RiskEffect">Points gained (or lost) by answering the unsure questions; <c>null</c> if there are none.</param>
public sealed record MockExamResultResponse(
    Guid Id,
    int ExerciseNumber,
    string Title,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    bool SubmittedLate,
    int QuestionCount,
    int CorrectCount,
    int IncorrectCount,
    int BlankCount,
    decimal PenaltyRatio,
    decimal Score,
    decimal MaxScore,
    decimal PassScore,
    bool Passed,
    IReadOnlyList<MockExamResultItem> Items,
    int UnsureCorrectCount = 0,
    int UnsureIncorrectCount = 0,
    decimal? RiskEffect = null);
