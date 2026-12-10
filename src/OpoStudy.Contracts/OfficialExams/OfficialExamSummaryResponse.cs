namespace OpoStudy.Contracts.OfficialExams;

/// <summary>An official exam of an exam (oposición) with the best attempt of the user. <paramref name="QuestionCount"/> counts the ordinary questions.</summary>
public sealed record OfficialExamSummaryResponse(
    Guid Id,
    string Title,
    string Organization,
    string CallReference,
    DateOnly HeldOn,
    int QuestionCount,
    int ReserveCount,
    int DurationMinutes,
    decimal MaxScore,
    decimal PassScore,
    IReadOnlyList<OfficialExamPartResponse> Parts,
    IReadOnlyList<OfficialExamSourceResponse> Sources,
    OfficialExamBestAttemptResponse? BestAttempt,
    int SubmittedAttempts);
