namespace OpoStudy.Contracts.Gradings;

/// <summary>
/// A grading. <c>Status</c> is <c>Pending</c>, <c>Processing</c>, <c>Completed</c> or <c>Failed</c>.
/// The rubric and the model answers are only included when it is <c>Completed</c>.
/// <c>XpEarned</c> (goal bonus included) is <c>null</c> unless it is <c>Completed</c> with its progress recorded.
/// <c>TimeSpentSeconds</c> is the time the user reported; <c>EstimatedMinutes</c> the duration of the case.
/// <c>Previous</c> is the completed grading of the same case this one was submitted after (<c>null</c> if none).
/// </summary>
public sealed record GradingResponse(
    Guid Id,
    Guid PracticalCaseId,
    string CaseTitle,
    string Status,
    int Attempts,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? CompletedAt,
    int MaxPoints,
    decimal? Score,
    string? Feedback,
    string? FailureCode,
    IReadOnlyList<GradingAnswerResponse> Answers,
    int? XpEarned,
    bool MetDailyGoal,
    int? TimeSpentSeconds = null,
    int EstimatedMinutes = 0,
    PreviousGradingResponse? Previous = null);

/// <summary>The previous completed grading of the same case. <c>Score</c> is <c>null</c> if it is not completed.</summary>
public sealed record PreviousGradingResponse(Guid Id, DateTimeOffset SubmittedAt, int MaxPoints, decimal? Score);

/// <summary>The answer to a part. <c>Score</c>, <c>Feedback</c>, <c>ModelAnswer</c> and <c>Criteria</c> are <c>null</c> until the grading is completed.</summary>
public sealed record GradingAnswerResponse(
    int Order,
    string Statement,
    string Text,
    int MaxPoints,
    decimal? Score,
    string? Feedback,
    string? ModelAnswer,
    IReadOnlyList<CriterionScoreResponse>? Criteria,
    decimal? PreviousScore = null);

/// <summary>A criterion of the rubric with the points awarded. <c>PreviousAwarded</c> is <c>null</c> without a comparable previous grading.</summary>
public sealed record CriterionScoreResponse(string Description, int Points, decimal Awarded, decimal? PreviousAwarded = null);
