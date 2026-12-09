namespace OpoStudy.Contracts.OfficialExams;

/// <summary>An official document the exam comes from (questionnaire, answer key, call).</summary>
public sealed record OfficialExamSourceResponse(string Label, string Url);
