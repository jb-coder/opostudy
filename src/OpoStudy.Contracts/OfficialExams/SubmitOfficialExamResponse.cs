namespace OpoStudy.Contracts.OfficialExams;

/// <summary>Result of submitting an official exam and the XP its answers earned.</summary>
public sealed record SubmitOfficialExamResponse(OfficialExamResultResponse Result, int XpGained);
