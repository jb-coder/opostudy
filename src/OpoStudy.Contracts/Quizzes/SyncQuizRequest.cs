namespace OpoStudy.Contracts.Quizzes;

/// <summary>
/// Syncs a quiz taken (fully or partly) offline. The id is chosen by whoever created the quiz, so repeating the
/// request changes nothing. For a quiz that already exists, only <paramref name="QuestionIds"/> and <paramref name="Answers"/> are used.
/// </summary>
/// <param name="Id">Id of the quiz.</param>
/// <param name="ExamId">Exam of the quiz.</param>
/// <param name="TopicId">Topic of the quiz. Required for <c>ByTopic</c>; must be <c>null</c> for <c>Random</c> and <c>DailySession</c>; optional for <c>Review</c>, <c>Custom</c> and <c>Retake</c>.</param>
/// <param name="Mode">Quiz mode. Accepted: <c>ByTopic</c>, <c>Random</c>, <c>Review</c>, <c>Custom</c>, <c>Retake</c>, <c>DailySession</c>, <c>Notes</c> and <c>Search</c>. Spaced review and bookmarks cannot be created offline.</param>
/// <param name="StartedAt">When the quiz started, according to the device.</param>
/// <param name="QuestionIds">Questions of the quiz, in order.</param>
/// <param name="Answers">Answers given offline and not yet sent.</param>
public sealed record SyncQuizRequest(
    Guid Id,
    Guid ExamId,
    Guid? TopicId,
    string Mode,
    DateTimeOffset StartedAt,
    IReadOnlyList<Guid> QuestionIds,
    IReadOnlyList<SyncAnswerRequest> Answers);