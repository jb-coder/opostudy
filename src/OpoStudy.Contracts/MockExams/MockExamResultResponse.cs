namespace OpoStudy.Contracts.MockExams;

/// <summary>Result of a submitted mock exam: score, counts and correction of every question.</summary>
/// <param name="UnsureCorrectCount">Correct answers marked "Unsure".</param>
/// <param name="UnsureIncorrectCount">Incorrect answers marked "Unsure".</param>
/// <param name="RiskEffect">Points gained (or lost) by answering the unsure questions; <c>null</c> if there are none.</param>
/// <param name="TimedAnswerCount">Answered questions that have a time.</param>
/// <param name="AverageSeconds">Average seconds of the timed answers, 1 decimal; <c>null</c> if there are none.</param>
/// <param name="ExamSecondsPerQuestion">Seconds per question of the real exam, 1 decimal.</param>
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
    decimal? RiskEffect = null,
    int TimedAnswerCount = 0,
    decimal? AverageSeconds = null,
    decimal ExamSecondsPerQuestion = 0);
