using OpoStudy.Contracts.Quizzes;

namespace OpoStudy.Contracts.OfficialExams;

/// <summary>A question of an official exam attempt. It never reveals the correct option nor whether the question was annulled.</summary>
public sealed record OfficialExamQuestionResponse(
    Guid QuestionId,
    int Order,
    int Number,
    int Part,
    bool IsReserve,
    string? CaseCode,
    string Statement,
    IReadOnlyList<QuizOptionResponse> Options);
