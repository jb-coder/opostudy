namespace OpoStudy.Contracts.Quizzes;

/// <summary>
/// Creates a quiz. With <paramref name="TopicId"/> it is a by-topic quiz; with <paramref name="TopicIds"/> it covers
/// those topics (a custom quiz if there are several); with neither, a random one over the whole exam.
/// <paramref name="TopicId"/> and <paramref name="TopicIds"/> cannot be combined; an empty list equals <c>null</c>.
/// With <paramref name="MistakesOnly"/> only the questions the user currently has wrong are used (a review).
/// With <paramref name="DueOnly"/> only the questions due for spaced review today are used, the most overdue first.
/// With <paramref name="BookmarkedOnly"/> only the questions the user bookmarked are used.
/// With <paramref name="UnseenOnly"/> only the questions the user has never answered are used (a custom quiz).
/// With <paramref name="NotedOnly"/> only the questions the user has a note on are used.
/// With <paramref name="QuestionIds"/> only those questions (the active ones of the exam's topics) are used: a search quiz.
/// At most one of <paramref name="MistakesOnly"/>, <paramref name="DueOnly"/>, <paramref name="BookmarkedOnly"/>,
/// <paramref name="UnseenOnly"/>, <paramref name="NotedOnly"/> and <paramref name="QuestionIds"/> can be set, and
/// <paramref name="QuestionIds"/> cannot be combined with <paramref name="TopicId"/> or <paramref name="TopicIds"/>.
/// </summary>
public sealed record CreateQuizRequest(
    Guid ExamId,
    Guid? TopicId,
    int QuestionCount,
    bool MistakesOnly = false,
    bool DueOnly = false,
    bool BookmarkedOnly = false,
    IReadOnlyList<Guid>? TopicIds = null,
    bool UnseenOnly = false,
    bool NotedOnly = false,
    IReadOnlyList<Guid>? QuestionIds = null);
