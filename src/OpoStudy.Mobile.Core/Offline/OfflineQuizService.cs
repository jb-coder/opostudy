using Microsoft.Extensions.Logging;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Core.Offline;

/// <param name="random">Source of the random question choice; tests pass a seeded one.</param>
public sealed partial class OfflineQuizService(
    LocalQuizStore store,
    KnownMistakeStore mistakes,
    IOfflineContentStore content,
    IAuthService auth,
    TimeProvider time,
    ILogger<OfflineQuizService> logger,
    Random? random = null) : IOfflineQuizService
{
    private const string RandomMode = "Random";
    private const string ByTopicMode = "ByTopic";
    private const string ReviewMode = QuizTitles.ReviewMode;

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

    public async Task<OfflineAnswerResult> AnswerAsync(Guid quizId, Guid questionId, Guid optionId, CancellationToken cancellationToken = default)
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
            new LocalAnswer(questionId, optionId, time.GetUtcNow(), feedback.IsCorrect, Synced: false),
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
    }

    private string RequireUser() =>
        auth.UserId ?? throw new InvalidOperationException("There is no signed-in user.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not update the known mistakes ({ExceptionType})")]
    private partial void LogRecordAnswerFailed(Exception exception, string? exceptionType);
}
