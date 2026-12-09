namespace OpoStudy.Contracts.OfficialExams;

/// <summary>A case (supuesto) of an official exam with the statement its questions share.</summary>
public sealed record OfficialExamCaseResponse(string Code, string Title, string Statement);
