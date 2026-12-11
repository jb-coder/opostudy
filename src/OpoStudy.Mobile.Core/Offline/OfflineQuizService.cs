using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Core.Offline;

/// <param name="random">Source of the random question choice; tests pass a seeded one.</param>
public sealed partial class OfflineQuizService(
    LocalQuizStore store,
    KnownMistakeStore mistakes,
    DailySessionStore dailySessions,
    ISavedQuizSetupStore savedSetups,
    IOfflineContentStore content,
    IAuthService auth,
    TimeProvider time,
    ILogger<OfflineQuizService> logger,
    Random? random = null) : IOfflineQuizService
{
    private const string RandomMode = "Random";
    private const string ByTopicMode = "ByTopic";
    private const string ReviewMode = QuizTitles.ReviewMode;
    private const string PracticeSource = "Practice";

    private readonly Random _random = random ?? Random.Shared;

    public async Task<QuizResponse> CreateAsync(Guid examId, Guid? topicId, int questionCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionCount);
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);

        var topics = topicId is { } id ? offline.Topics.Where(t => t.Id == id) : offline.Topics;
        var pool = topics.SelectMany(t => t.Questions).ToArray();
        if (pool.Length == 0)
        {
            throw new OfflineQuizException(OfflineQuizException.NoQuestionsAvailable);
        }

        _random.Shuffle(pool);
        var chosen = pool.Take(questionCount).Select(q => q.Id).ToArray();
        var title = topicId is null ? QuizTitles.RandomQuiz : QuizTitles.ForTopic(topics.First().Title, mistakesOnly: false);
        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            topicId,
            topicId is null ? RandomMode : ByTopicMode,
            title,
            time.GetUtcNow(),
            chosen,
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    public async Task<QuizResponse> CreateReviewAsync(Guid examId, Guid? topicId, int questionCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionCount);
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);
        var known = await mistakes.GetAsync(userId, examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.MistakesNeedConnection);

        var topics = topicId is { } id ? offline.Topics.Where(t => t.Id == id) : offline.Topics;
        var pool = topics.SelectMany(t => t.Questions).Where(q => known.TopicByQuestion.ContainsKey(q.Id)).Select(q => q.Id).ToArray();
        if (pool.Length == 0)
        {
            throw new OfflineQuizException(OfflineQuizException.NoQuestionsAvailable);
        }

        _random.Shuffle(pool);
        var title = topicId is null ? QuizTitles.ReviewAll : QuizTitles.ForTopic(topics.First().Title, mistakesOnly: true);
        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            topicId,
            ReviewMode,
            title,
            time.GetUtcNow(),
            [.. pool.Take(questionCount)],
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    public async Task<QuizResponse> CreateCustomAsync(
        Guid examId,
        IReadOnlyCollection<Guid>? topicIds,
        int questionCount,
        CustomQuizFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionCount);
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);

        var topics = topicIds is { Count: > 0 } ? [.. offline.Topics.Where(t => topicIds.Contains(t.Id))] : offline.Topics.ToList();
        IEnumerable<Guid> candidates = topics.SelectMany(t => t.Questions).Select(q => q.Id);
        string emptyMessage = OfflineQuizException.NoQuestionsAvailable;
        switch (filter)
        {
            case CustomQuizFilter.Mistakes:
                var known = await mistakes.GetAsync(userId, examId, cancellationToken)
                    ?? throw new OfflineQuizException(OfflineQuizException.MistakesNeedConnection);
                candidates = candidates.Where(known.TopicByQuestion.ContainsKey);
                break;
            case CustomQuizFilter.Unseen:
                var answered = await mistakes.GetAnsweredAsync(userId, examId, cancellationToken)
                    ?? throw new OfflineQuizException(OfflineQuizException.UnseenNeedsConnection);
                candidates = candidates.Where(id => !answered.Contains(id));
                emptyMessage = OfflineQuizException.NoUnseenQuestions;
                break;
        }

        var pool = candidates.ToArray();
        if (pool.Length == 0)
        {
            throw new OfflineQuizException(emptyMessage);
        }

        _random.Shuffle(pool);
        var wholeExam = topicIds is not { Count: > 0 };
        Guid? topicId = topics.Count == 1 && !wholeExam ? topics[0].Id : null;
        var (mode, title) = filter switch
        {
            CustomQuizFilter.Mistakes => (ReviewMode, topicId is null ? QuizTitles.ReviewAll : QuizTitles.ForTopic(topics[0].Title, mistakesOnly: true)),
            CustomQuizFilter.All when topicId is not null => (ByTopicMode, QuizTitles.ForTopic(topics[0].Title, mistakesOnly: false)),
            CustomQuizFilter.All when wholeExam => (RandomMode, QuizTitles.RandomQuiz),
            _ => (QuizTitles.CustomMode, QuizTitles.Custom),
        };
        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            topicId,
            mode,
            title,
            time.GetUtcNow(),
            [.. pool.Take(questionCount)],
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    public Task SaveAnsweredAsync(Guid examId, AnsweredQuestionsResponse response, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);

        return mistakes.ReplaceAnsweredAsync(RequireUser(), examId, [.. response.QuestionIds], time.GetUtcNow(), cancellationToken);
    }

    public async Task SaveMistakesAsync(Guid examId, MistakeSummaryResponse summary, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken);
        var topicByQuestion = offline?.Topics
            .SelectMany(t => t.Questions.Select(q => (QuestionId: q.Id, TopicId: t.Id)))
            .GroupBy(x => x.QuestionId)
            .ToDictionary(g => g.Key, g => g.First().TopicId);
        await mistakes.ReplaceAsync(userId, examId, summary, time.GetUtcNow(), topicByQuestion, cancellationToken);
    }

    public async Task<MistakeSummaryResponse?> GetKnownMistakesAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        if (await mistakes.GetAsync(userId, examId, cancellationToken) is not { } known
            || await content.GetAsync(examId, cancellationToken) is not { } offline)
        {
            return null;
        }

        var topics = offline.Topics
            .OrderBy(t => t.Number)
            .Select(t =>
            {
                IReadOnlyList<Guid> ids = [.. t.Questions.Select(q => q.Id).Where(known.TopicByQuestion.ContainsKey).Order()];
                return new TopicMistakeCountResponse(t.Id, ids.Count, ids);
            })
            .Where(t => t.Count > 0)
            .ToList();
        return new MistakeSummaryResponse(topics.Sum(t => t.Count), topics);
    }

    public async Task RecordAnswerAsync(Guid examId, Guid questionId, bool isCorrect, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken);
        Guid? topicId = offline?.Topics.FirstOrDefault(t => t.Questions.Any(q => q.Id == questionId))?.Id;
        await mistakes.ApplyAnswerAsync(userId, examId, questionId, topicId, isCorrect, cancellationToken);
        await mistakes.AddAnsweredAsync(userId, examId, questionId, cancellationToken);
        await dailySessions.RemoveQuestionAsync(userId, examId, questionId, cancellationToken);
    }

    public Task SaveDailySessionAsync(Guid examId, DailySessionResponse response, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);

        return dailySessions.ReplaceAsync(RequireUser(), examId, response.Size, response.Items, time.GetUtcNow(), cancellationToken);
    }

    public async Task<DailySessionResponse?> GetDailySessionAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        if (await content.GetAsync(examId, cancellationToken) is not { } offline
            || await dailySessions.GetAsync(userId, examId, cancellationToken) is not { } stored)
        {
            return null;
        }

        return ComposeDailySession(examId, stored, offline);
    }

    public async Task<QuizResponse> CreateRetakeAsync(
        Guid examId,
        Guid? topicId,
        IReadOnlyList<Guid> questionIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(questionIds);
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);

        var cached = OfflineQuizBuilder.IndexQuestions(offline);
        var pool = questionIds.Distinct().Where(cached.ContainsKey).ToArray();
        if (pool.Length == 0)
        {
            throw new OfflineQuizException(OfflineQuizException.RetakeQuestionsNotCached);
        }

        _random.Shuffle(pool);
        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            topicId,
            QuizTitles.RetakeMode,
            QuizTitles.Retake,
            time.GetUtcNow(),
            pool,
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    public Task<QuizResponse> CreateNotesAsync(Guid examId, IReadOnlyList<Guid> questionIds, CancellationToken cancellationToken = default) =>
        CreateFromQuestionsAsync(examId, questionIds, QuizTitles.NotesMode, QuizTitles.Notes, OfflineQuizException.NoNotesAvailable, cancellationToken);

    public Task<QuizResponse> CreateSearchAsync(Guid examId, IReadOnlyList<Guid> questionIds, CancellationToken cancellationToken = default) =>
        CreateFromQuestionsAsync(examId, questionIds, QuizTitles.SearchMode, QuizTitles.Search, OfflineQuizException.NoQuestionsAvailable, cancellationToken);

    /// <summary>A topic-less quiz of the given mode with the ids that are in the cache (no duplicates, shuffled, at most 100).</summary>
    private async Task<QuizResponse> CreateFromQuestionsAsync(
        Guid examId,
        IReadOnlyList<Guid> questionIds,
        string mode,
        string title,
        string noQuestionsMessage,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(questionIds);
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);

        var cached = OfflineQuizBuilder.IndexQuestions(offline);
        var pool = questionIds.Distinct().Where(cached.ContainsKey).ToArray();
        if (pool.Length == 0)
        {
            throw new OfflineQuizException(noQuestionsMessage);
        }

        _random.Shuffle(pool);
        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            null,
            mode,
            title,
            time.GetUtcNow(),
            [.. pool.Take(QuestionNoteTexts.MaxQuizQuestions)],
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    public async Task<QuizResponse> CreateDailySessionAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var offline = await content.GetAsync(examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.NoContentDownloaded);
        var stored = await dailySessions.GetAsync(userId, examId, cancellationToken)
            ?? throw new OfflineQuizException(OfflineQuizException.DailySessionNeedsConnection);
        var session = ComposeDailySession(examId, stored, offline);
        if (session.Items.Count == 0)
        {
            throw new OfflineQuizException(OfflineQuizException.NoQuestionsAvailable);
        }

        var quiz = new LocalQuiz(
            Guid.CreateVersion7(),
            userId,
            examId,
            null,
            QuizTitles.DailySessionMode,
            QuizTitles.DailySession,
            time.GetUtcNow(),
            [.. session.Items.Select(i => i.QuestionId)],
            Finished: false);
        await store.InsertAsync(quiz, [], cancellationToken);
        return OfflineQuizBuilder.Build(quiz, [], offline)
            ?? throw new InvalidOperationException("A quiz built from the cache must be buildable.");
    }

    /// <summary>
    /// The remaining questions of the copy that are in the cache, in order, plus practice questions from the cache up to the
    /// size: one by one across the topics of the copy (by first appearance) and then the rest by number, random within each topic.
    /// </summary>
    private DailySessionResponse ComposeDailySession(Guid examId, StoredDailySession stored, OfflineContentResponse offline)
    {
        var cached = OfflineQuizBuilder.IndexQuestions(offline);
        var items = stored.Items.Where(i => cached.ContainsKey(i.QuestionId)).ToList();

        var missing = stored.Size - items.Count;
        if (missing > 0)
        {
            var inSession = items.Select(i => i.QuestionId).ToHashSet();
            var topicOrder = items.Select(i => i.TopicId).Distinct().ToList();
            var topics = topicOrder
                .Select(id => offline.Topics.FirstOrDefault(t => t.Id == id))
                .OfType<OfflineTopicResponse>()
                .Concat(offline.Topics.Where(t => !topicOrder.Contains(t.Id)).OrderBy(t => t.Number))
                .ToList();
            var queues = topics
                .Select(t =>
                {
                    var ids = t.Questions.Select(q => q.Id).Where(id => !inSession.Contains(id)).ToArray();
                    _random.Shuffle(ids);
                    return (TopicId: t.Id, Ids: new Queue<Guid>(ids));
                })
                .Where(q => q.Ids.Count > 0)
                .ToList();

            while (missing > 0 && queues.Count > 0)
            {
                foreach (var (topicId, ids) in queues)
                {
                    if (missing == 0)
                    {
                        break;
                    }

                    var questionId = ids.Dequeue();
                    if (inSession.Add(questionId))
                    {
                        items.Add(new DailySessionItemResponse(questionId, topicId, PracticeSource));
                        missing--;
                    }
                }

                queues.RemoveAll(q => q.Ids.Count == 0);
            }
        }

        int Count(string source) => items.Count(i => i.Source == source);
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        return new DailySessionResponse(
            examId,
            today,
            stored.Size,
            items.Count,
            Count("Due"),
            Count("Mistake"),
            Count("Unseen"),
            Count(PracticeSource),
            DailyGoal: 0,
            AnsweredToday: 0,
            GoalMetToday: false,
            items);
    }

    public async Task AdoptAsync(QuizResponse quiz, string title, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quiz);
        ArgumentNullException.ThrowIfNull(title);

        var userId = RequireUser();
        var now = time.GetUtcNow();
        var ordered = quiz.Questions.OrderBy(q => q.Order).ToList();
        var answers = ordered
            .Where(q => q.Feedback is not null)
            .Select(q => new LocalAnswer(q.QuestionId, q.Feedback!.SelectedOptionId, now, q.Feedback.IsCorrect, Synced: true))
            .ToList();
        var local = new LocalQuiz(
            quiz.Id,
            userId,
            quiz.ExamId,
            quiz.TopicId,
            quiz.Mode,
            title,
            quiz.StartedAt,
            [.. ordered.Select(q => q.QuestionId)],
            Finished: answers.Count == ordered.Count);
        await store.InsertAsync(local, answers, cancellationToken);
    }

    public async Task<QuizResponse?> GetAsync(Guid quizId, CancellationToken cancellationToken = default)
    {
        if (auth.UserId is not { } userId
            || await store.GetAsync(quizId, userId, cancellationToken) is not { } quiz
            || await content.GetAsync(quiz.ExamId, cancellationToken) is not { } offline)
        {
            return null;
        }

        return OfflineQuizBuilder.Build(quiz, await store.GetAnswersAsync(quizId, cancellationToken), offline);
    }

    public async Task<OfflineAnswerResult> AnswerAsync(Guid quizId, Guid questionId, Guid optionId, string? confidence = null, int? timeSpentMs = null, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var quiz = await store.GetAsync(quizId, userId, cancellationToken)
            ?? throw new InvalidOperationException("The local quiz does not exist.");
        if (!quiz.QuestionIds.Contains(questionId))
        {
            throw new InvalidOperationException("The question is not part of the quiz.");
        }

        var offline = await content.GetAsync(quiz.ExamId, cancellationToken);
        if (offline is null || !OfflineQuizBuilder.IndexQuestions(offline).TryGetValue(questionId, out var question))
        {
            throw new InvalidOperationException("The question is not in the offline content.");
        }

        if (question.Options.All(o => o.Id != optionId))
        {
            throw new InvalidOperationException("The option does not belong to the question.");
        }

        var feedback = OfflineQuizBuilder.Feedback(question, optionId);
        var finished = await store.AddAnswerAsync(
            quizId,
            new LocalAnswer(questionId, optionId, time.GetUtcNow(), feedback.IsCorrect, Synced: false, confidence, timeSpentMs),
            quiz.QuestionIds.Count,
            cancellationToken);

        // The answer is already saved: a failure updating the known mistakes must not turn it into an error.
        try
        {
            await RecordAnswerAsync(quiz.ExamId, questionId, feedback.IsCorrect, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogRecordAnswerFailed(ex, ex.GetType().FullName);
        }

        var answers = await store.GetAnswersAsync(quizId, cancellationToken);
        var correct = answers.Count(a => a.IsCorrect);
        return new OfflineAnswerResult(feedback, finished, correct, answers.Count - correct, answers.Count, quiz.QuestionIds.Count);
    }

    public async Task<LocalQuiz?> GetLatestUnfinishedAsync(CancellationToken cancellationToken = default) =>
        auth.UserId is { } userId ? await store.GetLatestUnfinishedAsync(userId, cancellationToken) : null;

    public async Task<int> PendingAnswerCountAsync(CancellationToken cancellationToken = default) =>
        auth.UserId is { } userId ? await store.CountPendingAnswersAsync(userId, cancellationToken) : 0;

    public Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return DeleteAllAsync(userId, cancellationToken);
    }

    private async Task DeleteAllAsync(string userId, CancellationToken cancellationToken)
    {
        await store.DeleteUserDataAsync(userId, cancellationToken);
        await mistakes.DeleteUserDataAsync(userId, cancellationToken);
        await dailySessions.DeleteUserDataAsync(userId, cancellationToken);
        await savedSetups.DeleteUserDataAsync(userId, cancellationToken);
    }

    private string RequireUser() =>
        auth.UserId ?? throw new InvalidOperationException("There is no signed-in user.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not update the known mistakes ({ExceptionType})")]
    private partial void LogRecordAnswerFailed(Exception exception, string? exceptionType);
}