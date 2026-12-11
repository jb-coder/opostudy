using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;

namespace OpoStudy.Domain.Quizzes;

/// <summary>A quiz taken by a user: the ordered set of questions and their answers.</summary>
public sealed class QuizAttempt
{
    private readonly List<QuizAnswer> _answers = [];

    private QuizAttempt()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ExamId { get; private set; }

    /// <summary>Topic of the quiz; <c>null</c> for random quizzes and for reviews of the whole exam.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>Practical case of the quiz; only for <see cref="QuizMode.PracticalCase"/>.</summary>
    public Guid? PracticalCaseId { get; private set; }

    public QuizMode Mode { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>Last time a question was answered (UTC). Informational data.</summary>
    public DateTimeOffset? LastAnsweredAt { get; private set; }

    /// <summary>Incremented by every <see cref="Answer"/>, so each answer always modifies the row (and the concurrency token) even if the timestamp repeats.</summary>
    public int Revision { get; private set; }

    /// <summary>The answers sorted by <see cref="QuizAnswer.Order"/>, whatever order the persistence loaded them in.</summary>
    public IReadOnlyList<QuizAnswer> Answers => [.. _answers.OrderBy(a => a.Order)];

    /// <summary>Copy of the rules of the exercise; only for mock exams.</summary>
    public MockExamRules? MockExam { get; private set; }

    /// <summary>Official exam of the attempt; only for <see cref="QuizMode.OfficialExam"/>.</summary>
    public Guid? OfficialExamId { get; private set; }

    /// <summary>Copy of the duration of the official exam taken when the attempt starts, so later changes to the exam do not affect it.</summary>
    public TimeSpan? OfficialExamDuration { get; private set; }

    /// <summary>Whether the official exam was passed; <c>null</c> until it is submitted.</summary>
    public bool? OfficialExamPassed { get; private set; }

    /// <summary>Score of a mock exam or an official exam; <c>null</c> until it is submitted.</summary>
    public decimal? Score { get; private set; }

    /// <summary>Time limit of a mock exam or an official exam (<c>null</c> for any other quiz).</summary>
    public DateTimeOffset? DeadlineAt => (MockExam?.Duration ?? OfficialExamDuration) is { } duration ? StartedAt + duration : null;

    private bool IsTimedExam => MockExam is not null || Mode == QuizMode.OfficialExam;

    /// <summary>
    /// A finished quiz is not necessarily fully answered: in a mock exam the questions left blank have no answer.
    /// </summary>
    public bool IsFinished => FinishedAt is not null;

    /// <summary>Questions left blank in a submitted mock exam or official exam; 0 while it is not finished.</summary>
    public int BlankCount => IsTimedExam && IsFinished ? _answers.Count(a => !a.IsAnswered) : 0;

    public bool Passed => Mode == QuizMode.OfficialExam
        ? OfficialExamPassed == true
        : MockExam is not null && Score is { } score && score >= MockExam.PassScore;

    /// <summary>Whether the mock exam or official exam was submitted after its deadline plus <see cref="Limits.MockExamSubmissionGrace"/>.</summary>
    public bool IsSubmittedLate => DeadlineAt is { } deadline && FinishedAt > deadline + Limits.MockExamSubmissionGrace;

    public int CorrectCount => _answers.Count(a => a.IsCorrect == true);
    public int IncorrectCount => _answers.Count(a => a.IsCorrect == false);

    public static QuizAttempt Create(
        Guid userId,
        Guid examId,
        Guid? topicId,
        QuizMode mode,
        IReadOnlyList<Guid> questionIds,
        DateTimeOffset now) =>
        Create(Guid.CreateVersion7(), userId, examId, topicId, mode, questionIds, now);

    /// <summary>Creates a quiz with an id chosen by the creator (e.g. the app, when it creates the quiz offline).</summary>
    public static QuizAttempt Create(
        Guid id,
        Guid userId,
        Guid examId,
        Guid? topicId,
        QuizMode mode,
        IReadOnlyList<Guid> questionIds,
        DateTimeOffset now)
    {
        if (mode == QuizMode.MockExam)
        {
            throw new DomainRuleException("quiz.invalid_mode", "Un simulacro solo se crea con sus reglas.");
        }

        if (mode == QuizMode.PracticalCase)
        {
            throw new DomainRuleException("quiz.invalid_mode", "Un test de supuesto solo se crea desde su supuesto.");
        }

        if (mode == QuizMode.OfficialExam)
        {
            throw new DomainRuleException("quiz.invalid_mode", "Un examen oficial solo se crea desde el propio examen.");
        }

        return Build(id, userId, examId, topicId, mode, questionIds, now);
    }

    /// <summary>Creates a mock exam with a copy of the rules of its exercise.</summary>
    public static QuizAttempt CreateMockExam(
        Guid userId,
        Guid examId,
        MockExamRules rules,
        IReadOnlyList<Guid> questionIds,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(questionIds);

        if (questionIds.Count != rules.QuestionCount)
        {
            throw new DomainRuleException(
                "mock_exam.invalid_question_count",
                $"El simulacro necesita exactamente {rules.QuestionCount} preguntas.");
        }

        var attempt = Build(Guid.CreateVersion7(), userId, examId, null, QuizMode.MockExam, questionIds, now);
        attempt.MockExam = rules;
        return attempt;
    }

    /// <summary>Creates the test of a practical case: no topic, the questions of the case in the given order.</summary>
    public static QuizAttempt CreateForPracticalCase(
        Guid userId,
        Guid examId,
        Guid practicalCaseId,
        IReadOnlyList<Guid> questionIds,
        DateTimeOffset now)
    {
        var attempt = Build(Guid.CreateVersion7(), userId, examId, null, QuizMode.PracticalCase, questionIds, now);
        attempt.PracticalCaseId = practicalCaseId;
        return attempt;
    }

    /// <summary>Creates an attempt of an official exam: no topic, the questions in the order of the questionnaire and a copy of its duration.</summary>
    public static QuizAttempt CreateOfficialExam(Guid userId, OfficialExam exam, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(exam);

        var questionIds = exam.OrderedQuestions.Select(q => q.QuestionId).ToList();
        var attempt = Build(Guid.CreateVersion7(), userId, exam.ExamId, null, QuizMode.OfficialExam, questionIds, now, Limits.MaxOfficialExamQuestions);
        attempt.OfficialExamId = exam.Id;
        attempt.OfficialExamDuration = TimeSpan.FromMinutes(exam.DurationMinutes);
        return attempt;
    }

    private static QuizAttempt Build(
        Guid id,
        Guid userId,
        Guid examId,
        Guid? topicId,
        QuizMode mode,
        IReadOnlyList<Guid> questionIds,
        DateTimeOffset now,
        int maxQuestions = Limits.MaxQuestionsPerQuiz)
    {
        ArgumentNullException.ThrowIfNull(questionIds);

        if (id == Guid.Empty)
        {
            throw new DomainRuleException("quiz.invalid_id", "El identificador del test no es válido.");
        }

        if (mode == QuizMode.ByTopic && topicId is null)
        {
            throw new DomainRuleException("quiz.topic_required", "Un test por tema necesita un tema.");
        }

        if (mode == QuizMode.Random && topicId is not null)
        {
            throw new DomainRuleException("quiz.topic_not_allowed", "Un test aleatorio no tiene tema.");
        }

        if (questionIds.Count == 0 || questionIds.Count > maxQuestions)
        {
            throw new DomainRuleException(
                "quiz.invalid_question_count",
                $"Un test debe tener entre 1 y {maxQuestions} preguntas.");
        }

        if (questionIds.Distinct().Count() != questionIds.Count)
        {
            throw new DomainRuleException("quiz.duplicate_questions", "Un test no puede repetir preguntas.");
        }

        var attempt = new QuizAttempt
        {
            Id = id,
            UserId = userId,
            ExamId = examId,
            TopicId = topicId,
            Mode = mode,
            StartedAt = now.ToUniversalTime(),
        };
        for (var order = 0; order < questionIds.Count; order++)
        {
            attempt._answers.Add(QuizAnswer.Create(attempt.Id, questionIds[order], order));
        }

        return attempt;
    }

    public AnswerResult Answer(Question question, Guid optionId, DateTimeOffset now, AnswerConfidence? confidence = null, int? timeSpentMs = null)
    {
        ArgumentNullException.ThrowIfNull(question);
        now = now.ToUniversalTime();

        if (Mode is QuizMode.MockExam or QuizMode.OfficialExam)
        {
            throw new DomainRuleException(
                "mock_exam.answer_requires_submission",
                "En un simulacro las respuestas se envían todas juntas al entregarlo.");
        }

        if (IsFinished)
        {
            throw new DomainRuleException("quiz.finished", "El test ya está finalizado.");
        }

        var answer = _answers.SingleOrDefault(a => a.QuestionId == question.Id)
            ?? throw new DomainRuleException("quiz.foreign_question", "La pregunta no pertenece a este test.");

        if (answer.IsAnswered)
        {
            throw new DomainRuleException("quiz.already_answered", "La pregunta ya está respondida.");
        }

        var option = question.Options.SingleOrDefault(o => o.Id == optionId)
            ?? throw new DomainRuleException("quiz.foreign_option", "La opción no pertenece a la pregunta.");

        answer.Record(option.Id, option.IsCorrect, now, confidence, timeSpentMs);
        LastAnsweredAt = now;
        Revision++;
        if (_answers.TrueForAll(a => a.IsAnswered))
        {
            FinishedAt = now;
        }

        return new AnswerResult(option.IsCorrect, question.CorrectOption.Id);
    }

    /// <summary>
    /// Submits a mock exam. <paramref name="selections"/> maps question id to chosen option id; questions that are not in it stay blank.
    /// Everything is validated before anything is recorded.
    /// </summary>
    public IReadOnlyList<SubmittedAnswer> Submit(
        IReadOnlyCollection<Question> questions,
        IReadOnlyDictionary<Guid, Guid> selections,
        DateTimeOffset now,
        IReadOnlyDictionary<Guid, AnswerConfidence>? confidences = null,
        IReadOnlyDictionary<Guid, int>? timesSpentMs = null)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(selections);
        now = now.ToUniversalTime();

        if (Mode != QuizMode.MockExam || MockExam is null)
        {
            throw new DomainRuleException("quiz.not_mock_exam", "Este test no es un simulacro.");
        }

        var recorded = RecordSubmission(questions, selections, now, confidences, timesSpentMs);
        Score = MockExamScoring.Calculate(CorrectCount, IncorrectCount, MockExam.QuestionCount, MockExam.MaxScore, MockExam.PenaltyRatio);
        return [.. recorded.Select(r => new SubmittedAnswer(r.Answer.QuestionId, r.IsCorrect))];
    }

    /// <summary>
    /// Submits an official exam. Same validations as <see cref="Submit"/>. Sets the score and whether it was passed, and returns
    /// the answered questions that count (annulled questions and unused reserve ones give no progress).
    /// </summary>
    public IReadOnlyList<SubmittedAnswer> SubmitOfficialExam(
        OfficialExam exam,
        IReadOnlyCollection<Question> questions,
        IReadOnlyDictionary<Guid, Guid> selections,
        DateTimeOffset now,
        IReadOnlyDictionary<Guid, AnswerConfidence>? confidences = null,
        IReadOnlyDictionary<Guid, int>? timesSpentMs = null)
    {
        ArgumentNullException.ThrowIfNull(exam);
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(selections);
        now = now.ToUniversalTime();

        if (Mode != QuizMode.OfficialExam || OfficialExamId != exam.Id)
        {
            throw new DomainRuleException("quiz.not_official_exam", "Este test no es un examen oficial.");
        }

        var recorded = RecordSubmission(questions, selections, now, confidences, timesSpentMs);
        var score = OfficialExamScoring.Calculate(
            exam,
            _answers.Where(a => a.IsAnswered).ToDictionary(a => a.QuestionId, a => a.IsCorrect == true));
        Score = score.Total;
        OfficialExamPassed = score.Passed;

        var evaluable = exam.EvaluableQuestionIds().ToHashSet();
        return [.. recorded.Where(r => evaluable.Contains(r.Answer.QuestionId)).Select(r => new SubmittedAnswer(r.Answer.QuestionId, r.IsCorrect))];
    }

    /// <summary>Validates all the selections and then records them, closing the attempt. Nothing is recorded if any selection is not valid.</summary>
    private List<(QuizAnswer Answer, Guid OptionId, bool IsCorrect)> RecordSubmission(
        IReadOnlyCollection<Question> questions,
        IReadOnlyDictionary<Guid, Guid> selections,
        DateTimeOffset now,
        IReadOnlyDictionary<Guid, AnswerConfidence>? confidences = null,
        IReadOnlyDictionary<Guid, int>? timesSpentMs = null)
    {
        if (IsFinished)
        {
            throw new DomainRuleException("quiz.finished", "El test ya está finalizado.");
        }

        var recorded = new List<(QuizAnswer Answer, Guid OptionId, bool IsCorrect)>();
        foreach (var (questionId, optionId) in selections)
        {
            var answer = _answers.SingleOrDefault(a => a.QuestionId == questionId)
                ?? throw new DomainRuleException("quiz.foreign_question", "La pregunta no pertenece a este test.");
            var question = questions.FirstOrDefault(q => q.Id == questionId)
                ?? throw new DomainRuleException("quiz.foreign_question", "La pregunta no pertenece a este test.");
            var option = question.Options.SingleOrDefault(o => o.Id == optionId)
                ?? throw new DomainRuleException("quiz.foreign_option", "La opción no pertenece a la pregunta.");
            recorded.Add((answer, option.Id, option.IsCorrect));
        }

        foreach (var (answer, optionId, isCorrect) in recorded)
        {
            answer.Record(optionId, isCorrect, now, confidences is not null && confidences.TryGetValue(answer.QuestionId, out var c) ? c : null,
                timesSpentMs is not null && timesSpentMs.TryGetValue(answer.QuestionId, out var t) ? t : null);
        }

        FinishedAt = now;
        LastAnsweredAt = now;
        Revision++;
        return recorded;
    }
}

/// <summary>Outcome of one answered question of a submitted mock exam.</summary>
public sealed record SubmittedAnswer(Guid QuestionId, bool IsCorrect);

public sealed record AnswerResult(bool IsCorrect, Guid CorrectOptionId);