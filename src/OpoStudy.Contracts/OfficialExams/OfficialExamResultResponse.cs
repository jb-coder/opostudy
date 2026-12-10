namespace OpoStudy.Contracts.OfficialExams;

/// <summary>Result of a submitted official exam: score by part, whether it was passed and the correction of every question.</summary>
public sealed record OfficialExamResultResponse(
    Guid Id,
    Guid OfficialExamId,
    string Title,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    bool SubmittedLate,
    decimal Score,
    decimal MaxScore,
    decimal PassScore,
    bool Passed,
    IReadOnlyList<OfficialExamPartResultResponse> Parts,
    IReadOnlyList<OfficialExamCaseResponse> Cases,
    IReadOnlyList<OfficialExamSourceResponse> Sources,
    IReadOnlyList<OfficialExamResultItem> Items);
