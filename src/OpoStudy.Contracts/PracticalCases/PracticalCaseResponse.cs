namespace OpoStudy.Contracts.PracticalCases;

/// <summary>
/// A practical case with its parts. It never includes the rubric or the model answers.
/// <paramref name="Format"/> is <c>"Developed"</c> or <c>"Test"</c>; a test case has no parts and <paramref name="QuestionCount"/> active questions.
/// </summary>
public sealed record PracticalCaseResponse(
    Guid Id,
    Guid ExamId,
    string Title,
    string? Section,
    string Statement,
    int EstimatedMinutes,
    int MaxPoints,
    IReadOnlyList<PracticalCasePartResponse> Parts,
    string Format = "Developed",
    int QuestionCount = 0);
