using OpoStudy.Contracts.PracticalCases;

namespace OpoStudy.Contracts.Quizzes;

/// <summary>A quiz with its questions. <paramref name="Mode"/> is <c>"ByTopic"</c>, <c>"Random"</c>, <c>"Review"</c>, <c>"SpacedReview"</c>, <c>"Bookmarks"</c>, <c>"Notes"</c>, <c>"Search"</c>, <c>"Custom"</c>, <c>"Retake"</c> or <c>"PracticalCase"</c> (then <paramref name="PracticalCase"/> is set).</summary>
public sealed record QuizResponse(
    Guid Id,
    Guid ExamId,
    Guid? TopicId,
    string Mode,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int CorrectCount,
    int IncorrectCount,
    IReadOnlyList<QuizQuestionResponse> Questions,
    QuizPracticalCaseResponse? PracticalCase = null);