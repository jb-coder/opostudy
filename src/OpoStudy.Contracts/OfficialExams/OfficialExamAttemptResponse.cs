namespace OpoStudy.Contracts.OfficialExams;

/// <summary>An official exam attempt just started: its rules and its questions in the order of the questionnaire, without answers.</summary>
public sealed record OfficialExamAttemptResponse(
    Guid Id,
    Guid OfficialExamId,
    string Title,
    DateTimeOffset StartedAt,
    DateTimeOffset DeadlineAt,
    int DurationMinutes,
    decimal MaxScore,
    decimal PassScore,
    IReadOnlyList<OfficialExamPartResponse> Parts,
    IReadOnlyList<OfficialExamCaseResponse> Cases,
    IReadOnlyList<OfficialExamQuestionResponse> Questions);
