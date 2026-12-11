using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Quizzes;

namespace OpoStudy.Mobile.Core.Offline;

/// <summary>
/// Quizzes taken without the server: they are corrected with the cached content and the answers wait in a queue.
/// Every quiz belongs to the signed-in user (<c>IAuthService.UserId</c>); without a session nothing is read.
/// </summary>
public interface IOfflineQuizService
{
    /// <summary>
    /// Creates a quiz with random cached questions of the topic (or of the whole exam when <paramref name="topicId"/> is null),
    /// never more than the available ones. Throws <see cref="OfflineQuizException"/> when there are none.
    /// </summary>
    Task<QuizResponse> CreateAsync(Guid examId, Guid? topicId, int questionCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a <c>Review</c> quiz with known mistakes (see <see cref="GetKnownMistakesAsync"/>) of the topic or the whole exam.
    /// Throws <see cref="OfflineQuizException"/> without content, without a copy of the mistakes or without mistakes.
    /// </summary>
    Task<QuizResponse> CreateReviewAsync(Guid examId, Guid? topicId, int questionCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a custom quiz over the cached questions of <paramref name="topicIds"/> (the whole exam when <c>null</c>).
    /// <see cref="CustomQuizFilter.Unseen"/> excludes the questions answered according to the local copy
    /// (see <see cref="SaveAnsweredAsync"/>) and the user's local quizzes; <see cref="CustomQuizFilter.Mistakes"/> needs the mistakes copy.
    /// Throws <see cref="OfflineQuizException"/> without content, without the needed copy or without questions.
    /// </summary>
    Task<QuizResponse> CreateCustomAsync(
        Guid examId,
        IReadOnlyCollection<Guid>? topicIds,
        int questionCount,
        CustomQuizFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a <c>Retake</c> quiz with the <paramref name="questionIds"/> that are in the cache of the exam (no duplicates, shuffled),
    /// keeping <paramref name="topicId"/>. Throws <see cref="OfflineQuizException"/> without content or when none of them is cached.
    /// </summary>
    Task<QuizResponse> CreateRetakeAsync(Guid examId, Guid? topicId, IReadOnlyList<Guid> questionIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a <c>Notes</c> quiz with the <paramref name="questionIds"/> that are in the cache of the exam (no duplicates, shuffled,
    /// at most 100). Throws <see cref="OfflineQuizException"/> without content or when none of them is cached.
    /// </summary>
    Task<QuizResponse> CreateNotesAsync(Guid examId, IReadOnlyList<Guid> questionIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a <c>Search</c> quiz with the <paramref name="questionIds"/> that are in the cache of the exam (no duplicates, shuffled,
    /// at most 100). Throws <see cref="OfflineQuizException"/> without content or when none of them is cached.
    /// </summary>
    Task<QuizResponse> CreateSearchAsync(Guid examId, IReadOnlyList<Guid> questionIds, CancellationToken cancellationToken = default);

    /// <summary>Stores the server's answered questions of the exam as the local copy.</summary>
    Task SaveAnsweredAsync(Guid examId, AnsweredQuestionsResponse response, CancellationToken cancellationToken = default);

    /// <summary>Stores the server's mistakes of the exam as the local copy, keeping the answers not yet synced.</summary>
    Task SaveMistakesAsync(Guid examId, MistakeSummaryResponse summary, CancellationToken cancellationToken = default);

    /// <summary>The local copy of the mistakes limited to the cached content, or <c>null</c> without a copy or without content.</summary>
    Task<MistakeSummaryResponse?> GetKnownMistakesAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Stores the server's preview of today's session ("Estudiar hoy") of the exam as the local copy, replacing the previous one.</summary>
    Task SaveDailySessionAsync(Guid examId, DailySessionResponse response, CancellationToken cancellationToken = default);

    /// <summary>
    /// Today's session built from the local copy and the cached content: the questions of the copy not answered yet, completed
    /// with practice questions up to the copy's size. <c>null</c> without a copy or without content.
    /// The daily goal fields are not kept in the copy: they come as 0 / false.
    /// </summary>
    Task<DailySessionResponse?> GetDailySessionAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a <c>DailySession</c> quiz from <see cref="GetDailySessionAsync"/>. Throws <see cref="OfflineQuizException"/>
    /// without content, without a copy of the session or without questions.
    /// </summary>
    Task<QuizResponse> CreateDailySessionAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Applies an answer given online to the local copy of the mistakes.</summary>
    Task RecordAnswerAsync(Guid examId, Guid questionId, bool isCorrect, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores an online quiz that lost its connection, with the answers already given. Those answers are already on the
    /// server, so they are never queued. Adopting a quiz twice does nothing.
    /// </summary>
    Task AdoptAsync(QuizResponse quiz, string title, CancellationToken cancellationToken = default);

    /// <summary>The local quiz with the feedback of the answered questions, or <c>null</c> when it is unknown or cannot be built from the cache.</summary>
    Task<QuizResponse?> GetAsync(Guid quizId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Corrects the answer with the cache and queues it. Throws <see cref="InvalidOperationException"/> when the quiz or
    /// the question is unknown, the question is not in the cache or it was already answered.
    /// </summary>
    Task<OfflineAnswerResult> AnswerAsync(Guid quizId, Guid questionId, Guid optionId, string? confidence = null, int? timeSpentMs = null, CancellationToken cancellationToken = default);

    /// <summary>The most recent unfinished local quiz of the current user, or <c>null</c>.</summary>
    Task<LocalQuiz?> GetLatestUnfinishedAsync(CancellationToken cancellationToken = default);

    /// <summary>Answers of the current user waiting to be sent.</summary>
    Task<int> PendingAnswerCountAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes the local quizzes and answers of a user (when the account is deleted).</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default);
}