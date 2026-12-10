namespace OpoStudy.Domain.Exams;

/// <summary>A document the official exam comes from (questionnaire, answer key, call), stored with the exam.</summary>
public sealed record OfficialExamSource(string Label, string Url);

/// <summary>
/// A part of an official exam with its own score and penalty.
/// <paramref name="PenaltyDivisor"/> 0 means wrong answers do not subtract; <c>n</c> means each one subtracts 1/<c>n</c> of a correct answer.
/// </summary>
public sealed record OfficialExamPart(
    int Number,
    string Title,
    int OrdinaryCount,
    decimal MaxScore,
    decimal? PassScore,
    int PenaltyDivisor);

/// <summary>A case (supuesto) whose common statement several questions of the official exam refer to.</summary>
public sealed record OfficialExamCase(string Code, string Title, string Statement);

/// <summary>Input data of a question of an official exam (see <see cref="OfficialExam.SetQuestions"/>).</summary>
public sealed record OfficialExamQuestionData(
    Guid QuestionId,
    int Number,
    int PartNumber,
    bool IsReserve,
    bool IsAnnulled,
    string? CaseCode,
    string? OutdatedNote);
