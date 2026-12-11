using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Progress;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Users;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.Flashcards;

internal static class FlashcardsEndpoints
{
    private const int DefaultCount = 20;

    public static RouteGroupBuilder MapFlashcardsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/exams/{examId:guid}/flashcards", GetFlashcards)
            .WithName("GetFlashcards")
            .WithTags("Flashcards")
            .WithSummary("Monta un mazo de tarjetas (pregunta y respuesta, sin opciones) de un examen o de un tema")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        api.MapPost("/flashcards/reviews", ReviewFlashcard)
            .WithName("ReviewFlashcard")
            .WithTags("Flashcards")
            .WithSummary("Valora una tarjeta (la sabía o no): actualiza el repaso espaciado, el objetivo diario y el XP")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        return api;
    }

    private static async Task<Results<Ok<FlashcardDeckResponse>, ValidationProblem, ProblemHttpResult>> GetFlashcards(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        IOptions<FlashcardsOptions> options,
        CancellationToken cancellationToken,
        FlashcardSource source = FlashcardSource.All,
        Guid? topicId = null,
        int count = DefaultCount)
    {
        if (count is < 1 or > Limits.MaxQuestionsPerQuiz)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["count"] = [$"El número de tarjetas debe estar entre 1 y {Limits.MaxQuestionsPerQuiz}."],
            });
        }

        if (!Enum.IsDefined(source))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["source"] = ["El origen de las tarjetas no es válido."],
            });
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        if (topicId is { } requestedTopic
            && !await db.Topics.AnyAsync(t => t.Id == requestedTopic && t.ExamId == examId, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.TopicNotFound);
        }

        // Same active-question definition as POST /quizzes.
        var scoped = db.Questions.Where(q => q.IsActive && db.Topics.Any(t => t.Id == q.TopicId && t.ExamId == examId));
        if (topicId is { } scopeTopic)
        {
            scoped = scoped.Where(q => q.TopicId == scopeTopic);
        }

        var userId = user.Id;
        if (source == FlashcardSource.Bookmarked)
        {
            scoped = scoped.Where(q => db.QuestionBookmarks.Any(b => b.UserId == userId && b.QuestionId == q.Id));
        }

        // Phase 1 (SQL): ordered batches of lightweight rows. Eligibility is a C# rule, so it is applied in memory;
        // if a batch does not yield enough eligible cards, the next one excludes the ids already scanned (the random order
        // is not stable across queries, so Skip cannot be used). Passes are capped to bound the work.
        var batchSize = options.Value.ScanBatchSize;
        var scannedIds = new List<Guid>();
        var eligible = new List<Scanned>();
        var excluded = 0;
        DateOnly? dueToday = source == FlashcardSource.Due ? user.TodayAt(timeProvider.GetUtcNow()) : null;
        for (var pass = 0; pass < options.Value.MaxScanPasses && eligible.Count < count; pass++)
        {
            var remaining = scoped.Where(q => !scannedIds.Contains(q.Id));
            IQueryable<Scanned> scan;
            if (dueToday is { } today)
            {
                // Most overdue first, then random among the same day.
                scan = db.ReviewSchedules
                    .Where(r => r.UserId == userId && r.DueOn <= today)
                    .Join(remaining, r => r.QuestionId, q => q.Id, (r, q) => new { r.DueOn, Question = q })
                    .OrderBy(x => x.DueOn)
                    .ThenBy(_ => EF.Functions.Random())
                    .Select(x => new Scanned(
                        x.Question.Id, x.Question.Statement, x.Question.Options.Where(o => o.IsCorrect).Select(o => o.Text).First()));
            }
            else
            {
                scan = remaining
                    .OrderBy(_ => EF.Functions.Random())
                    .Select(q => new Scanned(q.Id, q.Statement, q.Options.Where(o => o.IsCorrect).Select(o => o.Text).First()));
            }

            var batch = await scan.Take(batchSize).ToListAsync(cancellationToken);
            var batchEligible = batch.Where(c => FlashcardEligibility.IsEligible(c.Statement, c.Answer)).ToList();
            eligible.AddRange(batchEligible);
            excluded += batch.Count - batchEligible.Count;
            scannedIds.AddRange(batch.Select(c => c.QuestionId));
            if (batch.Count < batchSize)
            {
                break;
            }
        }

        var selectedIds = eligible.Take(count).Select(c => c.QuestionId).ToList();

        // Phase 2 (SQL): the full card data only for the selected questions, in the phase 1 order.
        var details = await db.Questions
            .Where(q => selectedIds.Contains(q.Id))
            .Select(q => new FlashcardResponse(
                q.Id,
                q.TopicId!.Value,
                db.Topics.Where(t => t.Id == q.TopicId).Select(t => t.Title).First(),
                q.Statement,
                q.Options.Where(o => o.IsCorrect).Select(o => o.Text).First(),
                q.Explanation,
                q.LegalReference,
                q.SourceUrl))
            .ToDictionaryAsync(c => c.QuestionId, cancellationToken);

        IReadOnlyList<FlashcardResponse> cards = [.. selectedIds.Where(details.ContainsKey).Select(id => details[id])];
        return TypedResults.Ok(new FlashcardDeckResponse(cards, excluded));
    }

    private static async Task<Results<Ok<FlashcardReviewResponse>, ValidationProblem, ProblemHttpResult>> ReviewFlashcard(
        FlashcardReviewRequest request,
        CurrentUserService currentUser,
        ProgressRecorder progress,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request.QuestionId == Guid.Empty)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["questionId"] = ["La pregunta es obligatoria."],
            });
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var questionId = request.QuestionId;
        var question = await db.Questions
            .AsNoTracking()
            .Where(q => q.Id == questionId
                && q.IsActive
                && db.Topics.Any(t => t.Id == q.TopicId && db.Exams.Any(e => e.Id == t.ExamId && e.IsActive)))
            .Select(q => new { q.Statement, Answer = q.Options.Where(o => o.IsCorrect).Select(o => o.Text).First() })
            .FirstOrDefaultAsync(cancellationToken);
        if (question is null)
        {
            return DomainErrors.Problem(DomainErrors.QuestionNotFound);
        }

        if (!FlashcardEligibility.IsEligible(question.Statement, question.Answer))
        {
            return DomainErrors.Problem(DomainErrors.FlashcardNotEligible);
        }

        // A concurrency conflict on save is translated by the exception handler, as in SubmitAnswer.
        // Only the first rating of a question each day grants XP and counts for the daily goal.
        var recorded = await progress.RecordAnswerAsync(
            user, questionId, isCorrect: request.Knew, timeProvider.GetUtcNow(), confidence: null, cancellationToken,
            xpOverride: XpRules.Flashcard, countOncePerDay: true);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new FlashcardReviewResponse(recorded.Daily, recorded.Xp));
    }

    private sealed record Scanned(Guid QuestionId, string Statement, string Answer);
}
