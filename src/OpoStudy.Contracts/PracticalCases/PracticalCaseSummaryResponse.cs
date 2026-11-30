namespace OpoStudy.Contracts.PracticalCases;

/// <summary>A practical case in the list of an exam. <paramref name="Format"/> is <c>"Developed"</c> or <c>"Test"</c>.</summary>
public sealed record PracticalCaseSummaryResponse(
    Guid Id,
    string Title,
    string? Section,
    int PartCount,
    int MaxPoints,
    int EstimatedMinutes,
    string Format = "Developed",
    int QuestionCount = 0);
