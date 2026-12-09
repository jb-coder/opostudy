namespace OpoStudy.Contracts.StudyPlans;

/// <summary>Study plan of an exam: exam date, countdown, suggested daily goal, coverage and readiness (overall and per topic).</summary>
public sealed record StudyPlanResponse(
    Guid ExamId,
    DateOnly Today,
    DateOnly? ExamDate,
    int? DaysLeft,
    int? SuggestedDailyGoal,
    int DailyGoal,
    int AvailableQuestionCount,
    int SeenQuestionCount,
    int PendingQuestionCount,
    int CoveragePercent,
    int ReadinessPercent,
    string Readiness,
    IReadOnlyList<TopicReadinessResponse> Topics);

/// <summary>Coverage and readiness of one topic. <c>Readiness</c> is the name of the level: NotStarted, Low, Medium or High.</summary>
public sealed record TopicReadinessResponse(
    Guid TopicId,
    int Number,
    string Title,
    string? Section,
    int AvailableQuestionCount,
    int SeenQuestionCount,
    int AnsweredCount,
    int CorrectCount,
    int CoveragePercent,
    int ReadinessPercent,
    string Readiness);
