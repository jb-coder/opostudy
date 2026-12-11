using System.Runtime.InteropServices;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Progress;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.Quizzes;

internal static class QuizzesEndpoints
{
    private const int DefaultTake = 20;
    private const int MaxTake = 50;

    public static RouteGroupBuilder MapQuizzesEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/quizzes", CreateQuiz)
            .WithName("CreateQuiz")
            .WithTags("Quizzes")
            .WithSummary("Crea un test por tema o aleatorio, sin revelar las respuestas")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapGet("/quizzes", ListQuizzes)
            .WithName("ListQuizzes")
            .WithTags("Quizzes")
            .WithSummary("Historial de tests del usuario (sin simulacros), del más reciente al más antiguo")
            .ProducesValidationProblem();

        api.MapGet("/quizzes/{quizId:guid}", GetQuiz)
            .WithName("GetQuiz")
            .WithTags("Quizzes")
            .WithSummary("Lee un test propio para retomarlo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/quizzes/{quizId:guid}/answers", SubmitAnswer)
            .WithName("SubmitAnswer")
            .WithTags("Quizzes")
            .WithSummary("Responde una pregunta del test y devuelve la aclaración")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/quizzes/{quizId:guid}/retake", RetakeQuiz)
            .WithName("RetakeQuiz")
            .WithTags("Quizzes")
            .WithSummary("Crea un test nuevo con las preguntas activas de un test propio, en orden aleatorio")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/quizzes/sync", SyncQuiz)
            .WithName("SyncQuiz")
            .WithTags("Quizzes")
            .WithSummary("Sincroniza un test hecho sin conexión: lo crea si no existe y aplica sus respuestas pendientes")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return api;
    }

    private static async Task<Results<Created<QuizResponse>, ValidationProblem, ProblemHttpResult>> CreateQuiz(
        CreateQuizRequest request,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.ExamId == Guid.Empty)
        {
            errors["examId"] = ["La oposición es obligatoria."];
        }

        if (request.TopicId == Guid.Empty)
        {
            errors["topicId"] = ["El tema no es válido."];
        }

        var topicIds = request.TopicIds is { Count: > 0 } requestedTopics ? requestedTopics.Distinct().ToList() : null;
        if (topicIds is not null && request.TopicId is not null)
        {
            errors["topicIds"] = ["Elige un tema o varios, no los dos."];
        }
        else if (topicIds is not null && (topicIds.Count > Limits.MaxTopicsPerQuiz || topicIds.Contains(Guid.Empty)))
        {
            errors["topicIds"] = [$"Los temas no son válidos (máximo {Limits.MaxTopicsPerQuiz})."];
        }

        if (request.QuestionCount is < 1 or > Limits.MaxQuestionsPerQuiz)
        {
            errors["questionCount"] = [$"El número de preguntas debe estar entre 1 y {Limits.MaxQuestionsPerQuiz}."];
        }

        var filters = new (bool Enabled, string Key)[]
        {
            (request.MistakesOnly, "mistakesOnly"),
            (request.DueOnly, "dueOnly"),
            (request.BookmarkedOnly, "bookmarkedOnly"),
            (request.UnseenOnly, "unseenOnly"),
            (request.NotedOnly, "notedOnly"),
            (request.QuestionIds is not null, "questionIds"),
        }.Where(f => f.Enabled).ToList();
        if (filters.Count > 1)
        {
            errors[filters[^1].Key] = ["Elige solo un tipo de repaso."];
        }
        else if (request.QuestionIds is { } searchIds)
        {
            if (request.TopicId is not null || topicIds is not null)
            {
                errors["questionIds"] = ["Las preguntas elegidas no se pueden combinar con un tema."];
            }
            else if (searchIds.Count == 0
                || searchIds.Count > Limits.MaxQuestionsPerQuiz
                || searchIds.Contains(Guid.Empty)
                || searchIds.Distinct().Count() != searchIds.Count)
            {
                errors["questionIds"] = [$"Las preguntas no son válidas (entre 1 y {Limits.MaxQuestionsPerQuiz}, sin repetir)."];
            }
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        if (!await db.Exams.AnyAsync(e => e.Id == request.ExamId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var examId = request.ExamId;

        // Scope: the topic, the topics or (neither) the whole exam.
        List<Guid>? scopeTopicIds = request.TopicId is { } singleTopic ? [singleTopic] : topicIds;
        if (scopeTopicIds is not null
            && await db.Topics.CountAsync(t => t.ExamId == examId && scopeTopicIds.Contains(t.Id), cancellationToken) != scopeTopicIds.Count)
        {
            return DomainErrors.Problem(DomainErrors.TopicNotFound);
        }

        Guid? attemptTopicId = scopeTopicIds is { Count: 1 } ? scopeTopicIds[0] : null;
        var scoped = db.Questions.Where(q => q.IsActive && db.Topics.Any(t => t.Id == q.TopicId && t.ExamId == examId));
        if (scopeTopicIds is not null)
        {
            scoped = scoped.Where(q => scopeTopicIds.Contains(q.TopicId!.Value));
        }

        IQueryable<Guid> candidates;
        QuizMode mode;
        var overdueFirst = false;
        if (request.MistakesOnly)
        {
            mode = QuizMode.Review;
            candidates = MistakeQueries.PendingMistakes(db, user.Id)
                .Join(scoped, m => m.QuestionId, q => q.Id, (m, q) => q.Id);
        }
        else if (request.BookmarkedOnly)
        {
            mode = QuizMode.Bookmarks;
            var bookmarkUserId = user.Id;
            candidates = scoped
                .Where(q => db.QuestionBookmarks.Any(b => b.UserId == bookmarkUserId && b.QuestionId == q.Id))
                .Select(q => q.Id);
        }
        else if (request.NotedOnly)
        {
            mode = QuizMode.Notes;
            var noteUserId = user.Id;
            candidates = scoped
                .Where(q => db.QuestionNotes.Any(n => n.UserId == noteUserId && n.QuestionId == q.Id))
                .Select(q => q.Id);
        }
        else if (request.QuestionIds is { } searchIds)
        {
            mode = QuizMode.Search;
            candidates = scoped.Where(q => searchIds.Contains(q.Id)).Select(q => q.Id);
        }
        else if (request.DueOnly)
        {
            mode = QuizMode.SpacedReview;
            overdueFirst = true;
            var userId = user.Id;
            var today = user.TodayAt(timeProvider.GetUtcNow());
            var due = db.ReviewSchedules
                .Where(r => r.UserId == userId && r.DueOn <= today)
                .Join(scoped, r => r.QuestionId, q => q.Id, (r, q) => new { r.QuestionId, r.DueOn });

            // Most overdue first, then random among the same day.
            candidates = due.OrderBy(r => r.DueOn).ThenBy(_ => EF.Functions.Random()).Select(r => r.QuestionId);
        }
        else if (request.UnseenOnly)
        {
            mode = QuizMode.Custom;
            var answered = AnsweredQuestionQueries.AnsweredQuestionIds(db, user.Id);
            candidates = scoped.Where(q => !answered.Contains(q.Id)).Select(q => q.Id);
        }
        else
        {
            mode = scopeTopicIds is null ? QuizMode.Random : scopeTopicIds.Count == 1 ? QuizMode.ByTopic : QuizMode.Custom;
            candidates = scoped.Select(q => q.Id);
        }

        var questionIds = await (overdueFirst ? candidates : candidates.OrderBy(_ => EF.Functions.Random()))
            .Take(request.QuestionCount)
            .ToListAsync(cancellationToken);
        if (questionIds.Count == 0)
        {
            return DomainErrors.Problem(
                request.MistakesOnly ? DomainErrors.QuizNoMistakes
                : request.BookmarkedOnly ? DomainErrors.QuizNoBookmarks
                : request.NotedOnly ? DomainErrors.QuizNoNotes
                : request.DueOnly ? DomainErrors.QuizNoDueReviews
                : request.UnseenOnly ? DomainErrors.QuizNoUnseenQuestions
                : DomainErrors.QuizNoQuestionsAvailable);
        }

        return await PersistNewQuizAsync(db, user.Id, examId, attemptTopicId, mode, questionIds, timeProvider.GetUtcNow(), cancellationToken);
    }

    private static async Task<Results<Created<QuizResponse>, ProblemHttpResult>> RetakeQuiz(
        Guid quizId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var original = await db.QuizAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == quizId && q.UserId == user.Id, cancellationToken);
        if (original is null)
        {
            return DomainErrors.Problem(DomainErrors.QuizNotFound);
        }

        if (original.Mode is QuizMode.MockExam or QuizMode.OfficialExam or QuizMode.PracticalCase)
        {
            return DomainErrors.Problem(DomainErrors.QuizRetakeNotAllowed);
        }

        var originalQuestionIds = original.Answers.Select(a => a.QuestionId).ToList();
        var examId = original.ExamId;
        var questionIds = await db.Questions
            .Where(q => originalQuestionIds.Contains(q.Id)
                && q.IsActive
                && db.Topics.Any(t => t.Id == q.TopicId && t.ExamId == examId))
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);
        if (questionIds.Count == 0)
        {
            return DomainErrors.Problem(DomainErrors.QuizNoQuestionsAvailable);
        }

        Random.Shared.Shuffle(CollectionsMarshal.AsSpan(questionIds));
        return await PersistNewQuizAsync(
            db, user.Id, examId, original.TopicId, QuizMode.Retake, questionIds, timeProvider.GetUtcNow(), cancellationToken);
    }

    /// <summary>Creates and saves a quiz with the questions in the given order and builds its <c>201</c> response.</summary>
    internal static async Task<Created<QuizResponse>> PersistNewQuizAsync(
        OpoStudyDbContext db,
        Guid userId,
        Guid examId,
        Guid? topicId,
        QuizMode mode,
        List<Guid> questionIds,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var attempt = QuizAttempt.Create(userId, examId, topicId, mode, questionIds, now);
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        var questions = await LoadQuestionsAsync(db, questionIds, cancellationToken);
        var bookmarked = await LoadBookmarkedAsync(db, userId, questionIds, cancellationToken);
        return TypedResults.Created($"/api/v1/quizzes/{attempt.Id}", BuildQuizResponse(attempt, questions, bookmarked));
    }

    private static async Task<Results<Ok<IReadOnlyList<QuizSummaryResponse>>, ValidationProblem>> ListQuizzes(
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken,
        int skip = 0,
        int take = DefaultTake,
        bool startedOnly = false)
    {
        var errors = new Dictionary<string, string[]>();
        if (skip < 0)
        {
            errors["skip"] = ["El desplazamiento no puede ser negativo."];
        }

        if (take is < 1 or > MaxTake)
        {
            errors["take"] = [$"El tamaño de página debe estar entre 1 y {MaxTake}."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        // Projection straight from the query: attempts and answers are never materialized.
        var query = db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            // Mock exams and official exams have their own routes and cannot be resumed as a quiz (specs 0033 and 0060).
            .Where(a => a.Mode != QuizMode.MockExam && a.Mode != QuizMode.OfficialExam);

        if (startedOnly)
        {
            // Applied before Skip/Take so that paging runs over the filtered quizzes (spec 0058).
            query = query.Where(a => a.Answers.Any(x => x.IsCorrect != null));
        }

        var rows = await query
            .OrderByDescending(a => a.StartedAt)
            .ThenByDescending(a => a.Id)
            .Skip(skip)
            .Take(take)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                a.TopicId,
                TopicTitle = db.Topics.Where(t => t.Id == a.TopicId).Select(t => t.Title).FirstOrDefault(),
                a.Mode,
                PracticalCaseTitle = db.PracticalCases.Where(c => c.Id == a.PracticalCaseId).Select(c => c.Title).FirstOrDefault(),
                a.StartedAt,
                a.FinishedAt,
                QuestionCount = a.Answers.Count,
                CorrectCount = a.Answers.Count(x => x.IsCorrect == true),
                IncorrectCount = a.Answers.Count(x => x.IsCorrect == false),
            })
            .ToListAsync(cancellationToken);

        IReadOnlyList<QuizSummaryResponse> summaries =
        [
            .. rows.Select(r => new QuizSummaryResponse(
                r.Id,
                r.ExamId,
                r.TopicId,
                r.TopicTitle,
                r.Mode.ToString(),
                r.StartedAt,
                r.FinishedAt,
                r.QuestionCount,
                r.CorrectCount,
                r.IncorrectCount,
                r.PracticalCaseTitle)),
        ];
        return TypedResults.Ok(summaries);
    }

    private static async Task<Results<Ok<QuizResponse>, ProblemHttpResult>> GetQuiz(
        Guid quizId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var attempt = await db.QuizAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == quizId && q.UserId == user.Id, cancellationToken);
        if (attempt is null)
        {
            return DomainErrors.Problem(DomainErrors.QuizNotFound);
        }

        var quizQuestionIds = attempt.Answers.Select(a => a.QuestionId).ToList();
        var questions = await LoadQuestionsAsync(db, quizQuestionIds, cancellationToken);
        var bookmarked = await LoadBookmarkedAsync(db, user.Id, quizQuestionIds, cancellationToken);
        var practicalCase = await LoadPracticalCaseAsync(db, attempt, cancellationToken);
        return TypedResults.Ok(BuildQuizResponse(attempt, questions, bookmarked, practicalCase));
    }

    private static async Task<Results<Ok<AnswerFeedbackResponse>, ValidationProblem, ProblemHttpResult>> SubmitAnswer(
        Guid quizId,
        SubmitAnswerRequest request,
        CurrentUserService currentUser,
        ProgressRecorder progress,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.QuestionId == Guid.Empty)
        {
            errors["questionId"] = ["La pregunta es obligatoria."];
        }

        if (request.OptionId == Guid.Empty)
        {
            errors["optionId"] = ["La opción es obligatoria."];
        }

        if (!ConfidenceParser.TryParse(request.Confidence, out var confidence))
        {
            errors["confidence"] = [ConfidenceParser.ErrorMessage];
        }

        if (!TimeSpentValidator.IsValid(request.TimeSpentMs))
        {
            errors["timeSpentMs"] = [TimeSpentValidator.ErrorMessage];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var attempt = await db.QuizAttempts
            .FirstOrDefaultAsync(q => q.Id == quizId && q.UserId == user.Id, cancellationToken);
        if (attempt is null)
        {
            return DomainErrors.Problem(DomainErrors.QuizNotFound);
        }

        if (!attempt.Answers.Any(a => a.QuestionId == request.QuestionId))
        {
            return DomainErrors.Problem(DomainErrors.QuizForeignQuestion);
        }

        // IsActive is deliberately not checked: a question deactivated by the importer after the
        // quiz was created can still be answered, so an attempt in progress can always be finished.
        var question = await db.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken);
        if (question is null)
        {
            return DomainErrors.Problem(DomainErrors.QuizForeignQuestion);
        }

        // Domain rule violations are translated by DomainRuleExceptionHandler; so is a concurrency conflict on save.
        var now = timeProvider.GetUtcNow();
        var result = attempt.Answer(question, request.OptionId, now, confidence, request.TimeSpentMs);
        var recorded = await progress.RecordAnswerAsync(
            user, request.QuestionId, result.IsCorrect, now, confidence, cancellationToken, scheduleReview: attempt.Mode != QuizMode.PracticalCase);
        await db.SaveChangesAsync(cancellationToken);

        var feedback = new AnswerFeedback(
            request.OptionId,
            result.IsCorrect,
            result.CorrectOptionId,
            question.Explanation,
            question.LegalReference,
            question.SourceUrl);
        return TypedResults.Ok(new AnswerFeedbackResponse(
            question.Id,
            feedback,
            attempt.IsFinished,
            attempt.CorrectCount,
            attempt.IncorrectCount,
            attempt.Answers.Count(a => a.IsAnswered),
            attempt.Answers.Count,
            recorded.Daily,
            recorded.Xp));
    }

    private static async Task<Results<Ok<SyncQuizResponse>, ValidationProblem, ProblemHttpResult>> SyncQuiz(
        SyncQuizRequest request,
        CurrentUserService currentUser,
        ProgressRecorder progress,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var errors = ValidateSync(request);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var oldest = now - Limits.MaxOfflineAge;
        DateTimeOffset Clamp(DateTimeOffset time) => time > now ? now : time < oldest ? oldest : time;

        var attempt = await db.QuizAttempts.FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken);
        if (attempt is not null)
        {
            // Do not reveal anything about a quiz of another user.
            if (attempt.UserId != user.Id || !attempt.Answers.Select(a => a.QuestionId).SequenceEqual(request.QuestionIds))
            {
                return DomainErrors.Problem(DomainErrors.QuizSyncConflict);
            }
        }
        else
        {
            if (!Enum.TryParse<QuizMode>(request.Mode, ignoreCase: true, out var mode)
                || mode is not (QuizMode.ByTopic or QuizMode.Random or QuizMode.Review or QuizMode.Custom or QuizMode.DailySession or QuizMode.Retake or QuizMode.Notes or QuizMode.Search)
                || (mode == QuizMode.ByTopic && request.TopicId is null)
                || (mode == QuizMode.Random && request.TopicId is not null)
                || (mode == QuizMode.DailySession && request.TopicId is not null))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["mode"] = ["El modo del test no es válido: solo se crean sin conexión tests por tema, aleatorios, personalizados, repasos de falladas, tests de notas, tests de resultados de búsqueda o la sesión de estudiar hoy."],
                });
            }

            if (!await db.Exams.AnyAsync(e => e.Id == request.ExamId && e.IsActive, cancellationToken))
            {
                return DomainErrors.Problem(DomainErrors.ExamNotFound);
            }

            if (request.TopicId is { } topicId
                && !await db.Topics.AnyAsync(t => t.Id == topicId && t.ExamId == request.ExamId, cancellationToken))
            {
                return DomainErrors.Problem(DomainErrors.TopicNotFound);
            }

            // Questions deactivated since the app cached them are accepted: the cache can be stale.
            var requestedIds = request.QuestionIds;
            var examId = request.ExamId;
            var validCount = await db.Questions
                .Where(q => requestedIds.Contains(q.Id)
                    && db.Topics.Any(t => t.Id == q.TopicId && t.ExamId == examId && (request.TopicId == null || t.Id == request.TopicId)))
                .CountAsync(cancellationToken);
            if (validCount != requestedIds.Count)
            {
                return DomainErrors.Problem(DomainErrors.QuizInvalidQuestions);
            }

            attempt = QuizAttempt.Create(request.Id, user.Id, request.ExamId, request.TopicId, mode, requestedIds, Clamp(request.StartedAt));
            db.QuizAttempts.Add(attempt);
        }

        var questions = await LoadQuestionsAsync(db, [.. request.QuestionIds], cancellationToken);
        var answered = attempt.Answers.Where(a => a.IsAnswered).Select(a => a.QuestionId).ToHashSet();
        var ordered = request.Answers
            .Select((answer, index) => (Answer: answer, At: Clamp(answer.AnsweredAt), Index: index))
            .OrderBy(x => x.At)
            .ThenBy(x => x.Index);

        int accepted = 0, duplicates = 0, rejected = 0, xp = 0;
        foreach (var (answer, at, _) in ordered)
        {
            if (answered.Contains(answer.QuestionId))
            {
                duplicates++;
            }
            else if (!questions.TryGetValue(answer.QuestionId, out var question)
                || !question.Options.Any(o => o.Id == answer.OptionId))
            {
                rejected++;
            }
            else
            {
                var confidence = ConfidenceParser.ParseValidated(answer.Confidence);
                var result = attempt.Answer(question, answer.OptionId, at, confidence, answer.TimeSpentMs);
                var recorded = await progress.RecordAnswerAsync(
                    user, answer.QuestionId, result.IsCorrect, at, confidence, cancellationToken, scheduleReview: attempt.Mode != QuizMode.PracticalCase);
                xp += recorded.Xp.Gained;
                answered.Add(answer.QuestionId);
                accepted++;
            }
        }

        // Domain rule violations and concurrency conflicts are translated by the exception handler.
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new SyncQuizResponse(attempt.Id, accepted, duplicates, rejected, xp, attempt.IsFinished));
    }

    private static Dictionary<string, string[]> ValidateSync(SyncQuizRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Id == Guid.Empty)
        {
            errors["id"] = ["El identificador del test es obligatorio."];
        }

        if (request.ExamId == Guid.Empty)
        {
            errors["examId"] = ["La oposición es obligatoria."];
        }

        var questionIds = request.QuestionIds;
        if (questionIds is null || questionIds.Count is < 1 or > Limits.MaxQuestionsPerQuiz)
        {
            errors["questionIds"] = [$"El número de preguntas debe estar entre 1 y {Limits.MaxQuestionsPerQuiz}."];
        }
        else if (questionIds.Any(id => id == Guid.Empty) || questionIds.Distinct().Count() != questionIds.Count)
        {
            errors["questionIds"] = ["Las preguntas no pueden estar vacías ni repetidas."];
        }

        var answers = request.Answers;
        if (answers is null)
        {
            errors["answers"] = ["Las respuestas son obligatorias."];
        }
        else if (questionIds is not null && answers.Count > questionIds.Count)
        {
            errors["answers"] = ["No puede haber más respuestas que preguntas."];
        }
        else if (answers.Any(a => a.QuestionId == Guid.Empty || a.OptionId == Guid.Empty)
            || answers.Select(a => a.QuestionId).Distinct().Count() != answers.Count)
        {
            errors["answers"] = ["Las respuestas deben tener pregunta y opción, y no repetir la pregunta."];
        }
        else if (answers.Any(a => !ConfidenceParser.TryParse(a.Confidence, out _)))
        {
            errors["confidence"] = [ConfidenceParser.ErrorMessage];
        }
        else if (answers.Any(a => !TimeSpentValidator.IsValid(a.TimeSpentMs)))
        {
            errors["timeSpentMs"] = [TimeSpentValidator.ErrorMessage];
        }

        return errors;
    }

    /// <summary>The practical case of a test of a case (even if it was deactivated since, so the test can be resumed); <c>null</c> otherwise.</summary>
    internal static async Task<QuizPracticalCaseResponse?> LoadPracticalCaseAsync(
        OpoStudyDbContext db,
        QuizAttempt attempt,
        CancellationToken cancellationToken)
    {
        if (attempt.PracticalCaseId is not { } caseId)
        {
            return null;
        }

        return await db.PracticalCases
            .AsNoTracking()
            .Where(c => c.Id == caseId)
            .Select(c => new QuizPracticalCaseResponse(c.Id, c.Title, c.Statement, c.EstimatedMinutes))
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Every question of an attempt is guaranteed to exist: the importer never deletes questions (it
    // deactivates them) and the QuizAnswer -> Question foreign key is Restrict, so the database rejects
    // deleting a question that has answers. Inactive questions are loaded on purpose (see SubmitAnswer).
    internal static async Task<Dictionary<Guid, Question>> LoadQuestionsAsync(
        OpoStudyDbContext db,
        List<Guid> questionIds,
        CancellationToken cancellationToken) =>
        await db.Questions
            .AsNoTracking()
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, cancellationToken);

    // One query with the bookmarks of the user among the questions of the quiz.
    private static async Task<HashSet<Guid>> LoadBookmarkedAsync(
        OpoStudyDbContext db,
        Guid userId,
        List<Guid> questionIds,
        CancellationToken cancellationToken) =>
        [.. await db.QuestionBookmarks
            .AsNoTracking()
            .Where(b => b.UserId == userId && questionIds.Contains(b.QuestionId))
            .Select(b => b.QuestionId)
            .ToListAsync(cancellationToken)];

    internal static QuizResponse BuildQuizResponse(
        QuizAttempt attempt,
        Dictionary<Guid, Question> questions,
        HashSet<Guid> bookmarked,
        QuizPracticalCaseResponse? practicalCase = null)
    {
        var items = attempt.Answers
            .Select(answer =>
            {
                var question = questions[answer.QuestionId];
                AnswerFeedback? feedback = answer.IsAnswered
                    ? new AnswerFeedback(
                        answer.SelectedOptionId!.Value,
                        answer.IsCorrect == true,
                        question.CorrectOption.Id,
                        question.Explanation,
                        question.LegalReference,
                        question.SourceUrl)
                    : null;
                return new QuizQuestionResponse(
                    question.Id,
                    answer.Order,
                    question.Statement,
                    [.. question.Options.Select(o => new QuizOptionResponse(o.Id, o.Order, o.Text))],
                    feedback,
                    bookmarked.Contains(question.Id),
                    question.SourceChangedOn);
            })
            .ToList();

        return new QuizResponse(
            attempt.Id,
            attempt.ExamId,
            attempt.TopicId,
            attempt.Mode.ToString(),
            attempt.StartedAt,
            attempt.FinishedAt,
            attempt.CorrectCount,
            attempt.IncorrectCount,
            items,
            practicalCase);
    }
}