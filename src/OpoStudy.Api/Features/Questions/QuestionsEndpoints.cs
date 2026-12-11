using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using Npgsql;
using NpgsqlTypes;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.Questions;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.Questions;

internal static class QuestionsEndpoints
{
    public static RouteGroupBuilder MapQuestionsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/exams/{examId:guid}/questions/search", SearchQuestions)
            .WithName("SearchQuestions")
            .WithTags("Questions")
            .WithSummary("Busca preguntas de los temas de una oposición por texto (enunciado, opciones, aclaración y nota propia), por relevancia")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        api.MapPut("/questions/{questionId:guid}/bookmark", BookmarkQuestion)
            .WithName("BookmarkQuestion")
            .WithTags("Questions")
            .WithSummary("Marca una pregunta para repasarla después (idempotente)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        api.MapDelete("/questions/{questionId:guid}/bookmark", UnbookmarkQuestion)
            .WithName("UnbookmarkQuestion")
            .WithTags("Questions")
            .WithSummary("Quita la marca de una pregunta (idempotente)")
            .RequireAuthorization();

        api.MapGet("/question-notes", GetQuestionNotes)
            .WithName("GetQuestionNotes")
            .WithTags("Questions")
            .WithSummary("Lista las notas del usuario, las más recientes primero")
            .RequireAuthorization();

        api.MapPut("/questions/{questionId:guid}/note", SaveQuestionNote)
            .WithName("SaveQuestionNote")
            .WithTags("Questions")
            .WithSummary("Crea, edita o borra (texto vacío) la nota del usuario en una pregunta; gana la última edición")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization();

        api.MapPost("/questions/{questionId:guid}/reports", ReportQuestion)
            .WithName("ReportQuestion")
            .WithTags("Questions")
            .WithSummary("Reporta una pregunta que parece errónea")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();

        return api;
    }

    /// <summary>Weight added to the rank when an option or the user's own note matches (the statement and explanation are ranked by the vector itself).</summary>
    private const float SearchSecondaryMatchBoost = 0.1f;

    private static async Task<Results<Ok<QuestionSearchResponse>, ValidationProblem, ProblemHttpResult>> SearchQuestions(
        Guid examId,
        string? q,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        // The search text is user input: it is never logged, only passed as a parameter.
        var text = q?.Trim() ?? string.Empty;
        if (text.Length < Limits.MinSearchLength || text.Length > Limits.MaxSearchLength)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["q"] = [$"Escribe entre {Limits.MinSearchLength} y {Limits.MaxSearchLength} caracteres para buscar."],
            });
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        // A query made only of stop words is an empty tsquery: it matches nothing, so the result is empty.
        // Query 1: ids in relevance order (one extra row tells whether there are more results).
        var ids = await (
            from question in db.Questions.AsNoTracking()
            where question.IsActive && db.Topics.Any(t => t.Id == question.TopicId && t.ExamId == examId)
            let query = EF.Functions.WebSearchToTsQuery("es_unaccent", text)
            let optionMatch = question.Options.Any(o => EF.Property<NpgsqlTsVector>(o, "SearchVector").Matches(query))
            let noteMatch = db.QuestionNotes.Any(n => n.UserId == userId
                && n.QuestionId == question.Id
                && EF.Functions.ToTsVector("es_unaccent", n.Text).Matches(query))
            where EF.Property<NpgsqlTsVector>(question, "SearchVector").Matches(query) || optionMatch || noteMatch
            orderby EF.Property<NpgsqlTsVector>(question, "SearchVector").Rank(query)
                + (optionMatch ? SearchSecondaryMatchBoost : 0f)
                + (noteMatch ? SearchSecondaryMatchBoost : 0f) descending,
                question.Key
            select question.Id)
            .Take(Limits.MaxSearchResults + 1)
            .ToListAsync(cancellationToken);

        var hasMore = ids.Count > Limits.MaxSearchResults;
        if (hasMore)
        {
            ids.RemoveAt(ids.Count - 1);
        }

        if (ids.Count == 0)
        {
            return TypedResults.Ok(new QuestionSearchResponse([], false));
        }

        // Query 2: detail of those questions with their options and topic.
        var details = await (
            from question in db.Questions.AsNoTracking()
            where ids.Contains(question.Id)
            join t in db.Topics on question.TopicId equals t.Id
            select new
            {
                question.Id,
                TopicId = t.Id,
                t.Number,
                t.Title,
                question.Statement,
                Options = question.Options
                    .OrderBy(o => o.Order)
                    .Select(o => new QuestionSearchOptionResponse(o.Id, o.Text, o.IsCorrect))
                    .ToList(),
                question.Explanation,
                question.LegalReference,
                question.SourceUrl,
            })
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        var results = ids
            .Where(details.ContainsKey)
            .Select(id =>
            {
                var d = details[id];
                return new QuestionSearchResultResponse(
                    d.Id, d.TopicId, d.Number, d.Title, d.Statement, d.Options, d.Explanation, d.LegalReference, d.SourceUrl);
            })
            .ToList();
        return TypedResults.Ok(new QuestionSearchResponse(results, hasMore));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> BookmarkQuestion(
        Guid questionId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        // Questions of a practical case cannot be bookmarked: without the common statement they make no sense on their own.
        if (!await IsAvailableAsync(db, questionId, includePracticalCases: false, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.QuestionNotFound);
        }

        var userId = user.Id;
        if (await db.QuestionBookmarks.AnyAsync(b => b.UserId == userId && b.QuestionId == questionId, cancellationToken))
        {
            return TypedResults.NoContent();
        }

        db.QuestionBookmarks.Add(QuestionBookmark.Create(userId, questionId, timeProvider.GetUtcNow()));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: DbConstraintNames.QuestionBookmarksPrimaryKey,
        })
        {
            // A concurrent request bookmarked the same question first: the result is the same.
        }

        return TypedResults.NoContent();
    }

    private static async Task<NoContent> UnbookmarkQuestion(
        Guid questionId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        await db.QuestionBookmarks
            .Where(b => b.UserId == userId && b.QuestionId == questionId)
            .ExecuteDeleteAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<IReadOnlyList<QuestionNoteResponse>>> GetQuestionNotes(
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        // Bounded by Limits.MaxQuestionNotesPerUser, so no paging.
        return TypedResults.Ok<IReadOnlyList<QuestionNoteResponse>>(
            await NoteResponses(db, user.Id, questionId: null).ToListAsync(cancellationToken));
    }

    private static async Task<Results<Ok<QuestionNoteResponse>, NoContent, ValidationProblem, ProblemHttpResult>> SaveQuestionNote(
        Guid questionId,
        SaveQuestionNoteRequest request,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>();
        if (request.UpdatedAt == default)
        {
            errors["updatedAt"] = ["Falta la fecha de la nota."];
        }

        var text = request.Text?.Trim() ?? string.Empty;
        if (text.Length > QuestionNote.MaxTextLength)
        {
            errors["text"] = [$"La nota no puede superar los {QuestionNote.MaxTextLength} caracteres."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        if (!await IsAvailableAsync(db, questionId, includePracticalCases: true, cancellationToken, includeOfficialExams: true))
        {
            return DomainErrors.Problem(DomainErrors.QuestionNotFound);
        }

        // The client time cannot be later than the server's, so a note cannot be shielded with a future date.
        var now = timeProvider.GetUtcNow();
        var at = request.UpdatedAt < now ? request.UpdatedAt : now;

        // The writes below are conditional on the stored date, so two concurrent requests cannot make an older edit win.
        var exists = await db.QuestionNotes.AnyAsync(n => n.UserId == userId && n.QuestionId == questionId, cancellationToken);
        if (text.Length == 0)
        {
            if (exists)
            {
                var deleted = await db.QuestionNotes
                    .Where(n => n.UserId == userId && n.QuestionId == questionId && n.UpdatedAt <= at)
                    .ExecuteDeleteAsync(cancellationToken);
                if (deleted == 0)
                {
                    return await ServerNoteAsync(db, userId, questionId, cancellationToken);
                }
            }

            return TypedResults.NoContent();
        }

        if (!exists)
        {
            var created = await TryCreateNoteAsync(db, userId, questionId, text, at, cancellationToken);
            if (created == NoteCreation.LimitReached)
            {
                return DomainErrors.Problem(DomainErrors.QuestionNoteLimitReached);
            }

            if (created == NoteCreation.Created)
            {
                return TypedResults.Ok(await LoadNoteResponseAsync(db, userId, questionId, cancellationToken));
            }

            // A concurrent request created the note first: continue as if it already existed.
        }

        var updated = await db.QuestionNotes
            .Where(n => n.UserId == userId && n.QuestionId == questionId && n.UpdatedAt <= at)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(n => n.Text, text).SetProperty(n => n.UpdatedAt, at.ToUniversalTime()),
                cancellationToken);
        if (updated == 0)
        {
            return await ServerNoteAsync(db, userId, questionId, cancellationToken);
        }

        return TypedResults.Ok(await LoadNoteResponseAsync(db, userId, questionId, cancellationToken));
    }

    private enum NoteCreation
    {
        Created,
        LimitReached,
        AlreadyExists,
    }

    /// <summary>
    /// Counts the user's notes and inserts the new one atomically: a per-user advisory lock held until the transaction ends
    /// serializes concurrent creations of the same user, so the limit cannot be exceeded.
    /// </summary>
    private static Task<NoteCreation> TryCreateNoteAsync(
        OpoStudyDbContext db, Guid userId, Guid questionId, string text, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var lockKey = $"question-notes:{userId}";
        return db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // A retry starts from a clean tracker.
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);

            if (await db.QuestionNotes.CountAsync(n => n.UserId == userId, cancellationToken) >= Limits.MaxQuestionNotesPerUser)
            {
                return NoteCreation.LimitReached;
            }

            db.QuestionNotes.Add(QuestionNote.Create(userId, questionId, text, at));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return NoteCreation.Created;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: DbConstraintNames.QuestionNotesPrimaryKey,
            })
            {
                // The transaction is aborted and rolls back on dispose.
                db.ChangeTracker.Clear();
                return NoteCreation.AlreadyExists;
            }
        });
    }

    /// <summary>What the server holds after a write that lost against a newer edit: 200 with the note, or 204 if it is gone.</summary>
    private static async Task<Results<Ok<QuestionNoteResponse>, NoContent, ValidationProblem, ProblemHttpResult>> ServerNoteAsync(
        OpoStudyDbContext db, Guid userId, Guid questionId, CancellationToken cancellationToken)
    {
        var current = await NoteResponses(db, userId, questionId).FirstOrDefaultAsync(cancellationToken);
        return current is null ? TypedResults.NoContent() : TypedResults.Ok(current);
    }

    private static Task<QuestionNoteResponse> LoadNoteResponseAsync(OpoStudyDbContext db, Guid userId, Guid questionId, CancellationToken cancellationToken) =>
        NoteResponses(db, userId, questionId).FirstAsync(cancellationToken);

    /// <summary>
    /// Notes of the user, most recently edited first, with the question and its context (topic, practical case or official exam).
    /// Only notes of active questions that belong to an active exam; optionally just the one of <paramref name="questionId"/>.
    /// </summary>
    private static IQueryable<QuestionNoteResponse> NoteResponses(OpoStudyDbContext db, Guid userId, Guid? questionId) =>
        from n in db.QuestionNotes.AsNoTracking()
        where n.UserId == userId && (questionId == null || n.QuestionId == questionId)
        join q in db.Questions on n.QuestionId equals q.Id
        where q.IsActive
        let topic = db.Topics.FirstOrDefault(t => t.Id == q.TopicId)
        let practicalCase = db.PracticalCases.FirstOrDefault(c => c.Id == q.PracticalCaseId && c.IsActive)
        let officialExam = db.OfficialExams.FirstOrDefault(o => o.Id == q.OfficialExamId && o.IsActive)
        let examId = topic != null ? topic.ExamId
            : practicalCase != null ? practicalCase.ExamId
            : officialExam != null ? officialExam.ExamId
            : (Guid?)null
        where examId != null && db.Exams.Any(e => e.Id == examId && e.IsActive)
        orderby n.UpdatedAt descending
        select new QuestionNoteResponse(
            q.Id,
            examId!.Value,
            topic != null ? topic.Id : null,
            topic != null ? topic.Title
                : practicalCase != null ? practicalCase.Title
                : officialExam != null ? officialExam.Title
                : null,
            q.Statement,
            n.Text,
            n.UpdatedAt);

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> ReportQuestion(
        Guid questionId,
        CreateQuestionReportRequest request,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>();
        // Match a single enum name exactly: Enum.TryParse would also accept numbers and comma-separated flag lists.
        var reasonName = Enum.GetNames<QuestionReportReason>()
            .FirstOrDefault(name => string.Equals(name, request.Reason?.Trim(), StringComparison.OrdinalIgnoreCase));
        var reason = reasonName is null ? default : Enum.Parse<QuestionReportReason>(reasonName);
        if (reasonName is null)
        {
            errors["reason"] = ["Elige un motivo."];
        }

        var comment = request.Comment?.Trim();
        if (comment is { Length: > QuestionReport.MaxCommentLength })
        {
            errors["comment"] = [$"El comentario no puede superar los {QuestionReport.MaxCommentLength} caracteres."];
        }
        else if (errors.Count == 0 && reason == QuestionReportReason.Other && string.IsNullOrEmpty(comment))
        {
            errors["comment"] = ["Cuéntanos qué está mal."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        if (!await IsAvailableAsync(db, questionId, includePracticalCases: true, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.QuestionNotFound);
        }

        if (await db.QuestionReports.AnyAsync(
            r => r.UserId == userId && r.QuestionId == questionId && r.Status == QuestionReportStatus.Open,
            cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.QuestionAlreadyReported);
        }

        // A concurrent duplicate hits the partial unique index; DomainRuleExceptionHandler turns it into the same 409.
        db.QuestionReports.Add(QuestionReport.Create(userId, questionId, reason, comment, timeProvider.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Active question of an active exam (of a topic or, if requested, of an active practical case or official exam); anything else is reported as not found.
    /// </summary>
    private static Task<bool> IsAvailableAsync(
        OpoStudyDbContext db,
        Guid questionId,
        bool includePracticalCases,
        CancellationToken cancellationToken,
        bool includeOfficialExams = false) =>
        db.Questions.AnyAsync(
            q => q.Id == questionId
                && q.IsActive
                && (db.Topics.Any(t => t.Id == q.TopicId && db.Exams.Any(e => e.Id == t.ExamId && e.IsActive))
                    || (includePracticalCases
                        && db.PracticalCases.Any(c => c.Id == q.PracticalCaseId && c.IsActive
                            && db.Exams.Any(e => e.Id == c.ExamId && e.IsActive)))
                    || (includeOfficialExams
                        && db.OfficialExams.Any(o => o.Id == q.OfficialExamId && o.IsActive
                            && db.Exams.Any(e => e.Id == o.ExamId && e.IsActive)))),
            cancellationToken);
}
