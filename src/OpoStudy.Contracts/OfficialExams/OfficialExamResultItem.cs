using OpoStudy.Contracts.Quizzes;

namespace OpoStudy.Contracts.OfficialExams;

/// <summary>
/// Correction of one question of a submitted official exam.
/// <paramref name="Outcome"/> is "Correct", "Incorrect", "Blank", "Annulled" or "UnusedReserve"; the last two do not count, whether answered or not.
/// </summary>
public sealed record OfficialExamResultItem(
    Guid QuestionId,
    int Order,
    int Number,
    int Part,
    bool IsReserve,
    string? CaseCode,
    string Statement,
    IReadOnlyList<QuizOptionResponse> Options,
    Guid? SelectedOptionId,
    Guid CorrectOptionId,
    string Outcome,
    string Explanation,
    string LegalReference,
    string? OutdatedNote,
    string? SourceUrl,
    DateOnly? SourceChangedOn);
