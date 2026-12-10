using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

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
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/flashcards/reviews", ReviewFlashcard)
            .WithName("ReviewFlashcard")
            .WithTags("Flashcards")
            .WithSummary("Valora una tarjeta (la sabía o no): actualiza el repaso espaciado, el objetivo diario y el XP")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }

    private static async Task<Results<Ok<FlashcardDeckResponse>, ValidationProblem, ProblemHttpResult>> GetFlashcards(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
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

        List<Candidate> candidates;
        if (source == FlashcardSource.Due)
        {
            var today = user.TodayAt(timeProvider.GetUtcNow());
            candidates = await db.ReviewSchedules
                .Where(r => r.UserId == userId && r.DueOn <= today)
                .Join(scoped, r => r.QuestionId, q => q.Id, (r, q) => new { r.DueOn, Question = q })
                .Select(x => new Candidate(
                    x.Question.Id,
                    x.Question.TopicId!.Value,
                    db.Topics.Where(t => t.Id == x.Question.TopicId).Select(t => t.Title).First(),
                    x.Question.Statement,
                    x.Question.Options.Where(o => o.IsCorrect).Select(o => o.Text).First(),
                    x.Question.Explanation,
                    x.Question.LegalReference,
                    x.Question.SourceUrl,
                    x.DueOn))
                .ToListAsync(cancellationToken);
        }
        else
        {
            candidates = await scoped
                .Select(q => new Candidate(
                    q.Id,
                    q.TopicId!.Value,
                    db.Topics.Where(t => t.Id == q.TopicId).Select(t => t.Title).First(),
                    q.Statement,
                    q.Options.Where(o => o.IsCorrect).Select(o => o.Text).First(),
                    q.Explanation,
                    q.LegalReference,
                    q.SourceUrl,
                    null))
                .ToListAsync(cancellationToken);
        }

        var eligible = candidates.Where(c => FlashcardEligibility.IsEligible(c.Statement, c.Answer)).ToList();
        var excluded = candidates.Count - eligible.Count;

        IEnumerable<Candidate> ordered = source == FlashcardSource.Due
            // Most overdue first, then random among the same day.
            ? eligible.OrderBy(c => c.DueOn).ThenBy(_ => Random.Shared.Next())
            : eligible.OrderBy(_ => Random.Shared.Next());

        IReadOnlyList<FlashcardResponse> cards =
        [
            .. ordered.Take(count).Select(c => new FlashcardResponse(
                c.QuestionId, c.TopicId, c.TopicName, c.Statement, c.Answer, c.Explanation, c.LegalReference, c.SourceUrl)),
        ];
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
        var recorded = await progress.RecordAnswerAsync(
            user, questionId, isCorrect: request.Knew, timeProvider.GetUtcNow(), confidence: null, cancellationToken, xpOverride: XpRules.Flashcard);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new FlashcardReviewResponse(recorded.Daily, recorded.Xp));
    }

    private sealed record Candidate(
        Guid QuestionId,
        Guid TopicId,
        string TopicName,
        string Statement,
        string Answer,
        string? Explanation,
        string? LegalReference,
        string? SourceUrl,
        DateOnly? DueOn);
}