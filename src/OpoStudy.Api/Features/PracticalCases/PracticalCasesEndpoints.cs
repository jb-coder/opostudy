using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Quizzes;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.PracticalCases;

internal static class PracticalCasesEndpoints
{
    public static RouteGroupBuilder MapPracticalCasesEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/exams/{examId:guid}/practical-cases", ListPracticalCases)
            .WithName("ListExamPracticalCases")
            .WithTags("PracticalCases")
            .WithSummary("Lista los supuestos prácticos activos de una oposición")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapGet("/practical-cases/{id:guid}", GetPracticalCase)
            .WithName("GetPracticalCase")
            .WithTags("PracticalCases")
            .WithSummary("Devuelve un supuesto práctico con sus apartados, sin la rúbrica ni la respuesta modelo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/practical-cases/{id:guid}/quizzes", CreateQuiz)
            .WithName("CreatePracticalCaseQuiz")
            .WithTags("PracticalCases")
            .WithSummary("Crea el test de un supuesto tipo test con todas sus preguntas activas")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return api;
    }

    private static async Task<Results<Ok<IReadOnlyList<PracticalCaseSummaryResponse>>, ProblemHttpResult>> ListPracticalCases(
        Guid examId,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var rows = await db.PracticalCases
            .AsNoTracking()
            .Where(c => c.ExamId == examId && c.IsActive)
            .OrderBy(c => c.Key)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Section,
                PartCount = c.Parts.Count,
                MaxPoints = c.Parts.Sum(p => p.MaxPoints),
                c.EstimatedMinutes,
                c.Format,
                QuestionCount = db.Questions.Count(q => q.PracticalCaseId == c.Id && q.IsActive),
            })
            .ToListAsync(cancellationToken);
        IReadOnlyList<PracticalCaseSummaryResponse> cases =
        [
            .. rows.Select(r => new PracticalCaseSummaryResponse(
                r.Id, r.Title, r.Section, r.PartCount, r.MaxPoints, r.EstimatedMinutes, r.Format.ToString(), r.QuestionCount)),
        ];
        return TypedResults.Ok(cases);
    }

    private static async Task<Results<Ok<PracticalCaseResponse>, ProblemHttpResult>> GetPracticalCase(
        Guid id,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var practicalCase = await db.PracticalCases
            .AsNoTracking()
            .Where(c => c.Id == id && c.IsActive && db.Exams.Any(e => e.Id == c.ExamId && e.IsActive))
            .Select(c => new
            {
                c.Id,
                c.ExamId,
                c.Title,
                c.Section,
                c.Statement,
                c.EstimatedMinutes,
                c.Format,
                QuestionCount = db.Questions.Count(q => q.PracticalCaseId == c.Id && q.IsActive),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (practicalCase is null)
        {
            return DomainErrors.Problem(DomainErrors.PracticalCaseNotFound);
        }

        IReadOnlyList<PracticalCasePartResponse> parts = await db.Set<PracticalCasePart>()
            .AsNoTracking()
            .Where(p => p.PracticalCaseId == id)
            .OrderBy(p => p.Order)
            .Select(p => new PracticalCasePartResponse(p.Order, p.Statement, p.MaxPoints))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new PracticalCaseResponse(
            practicalCase.Id,
            practicalCase.ExamId,
            practicalCase.Title,
            practicalCase.Section,
            practicalCase.Statement,
            practicalCase.EstimatedMinutes,
            parts.Sum(p => p.MaxPoints),
            parts,
            practicalCase.Format.ToString(),
            practicalCase.QuestionCount));
    }

    private static async Task<Results<Created<QuizResponse>, ProblemHttpResult>> CreateQuiz(
        Guid id,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var practicalCase = await db.PracticalCases
            .AsNoTracking()
            .Where(c => c.Id == id && c.IsActive && db.Exams.Any(e => e.Id == c.ExamId && e.IsActive))
            .Select(c => new { c.Id, c.ExamId, c.Title, c.Statement, c.Format, c.EstimatedMinutes })
            .FirstOrDefaultAsync(cancellationToken);
        if (practicalCase is null)
        {
            return DomainErrors.Problem(DomainErrors.PracticalCaseNotFound);
        }

        if (practicalCase.Format != PracticalCaseFormat.Test)
        {
            return DomainErrors.Problem(DomainErrors.PracticalCaseNotTest);
        }

        // Ordinal order by key, the same as the order of the content file.
        var keyed = await db.Questions
            .AsNoTracking()
            .Where(q => q.PracticalCaseId == id && q.IsActive)
            .Select(q => new { q.Id, q.Key })
            .ToListAsync(cancellationToken);
        var questionIds = keyed.OrderBy(q => q.Key, StringComparer.Ordinal).Select(q => q.Id).ToList();
        if (questionIds.Count == 0)
        {
            return DomainErrors.Problem(DomainErrors.PracticalCaseNoQuestions);
        }

        var attempt = QuizAttempt.CreateForPracticalCase(user.Id, practicalCase.ExamId, practicalCase.Id, questionIds, timeProvider.GetUtcNow());
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        var questions = await QuizzesEndpoints.LoadQuestionsAsync(db, questionIds, cancellationToken);
        var response = QuizzesEndpoints.BuildQuizResponse(
            attempt,
            questions,
            [],
            new QuizPracticalCaseResponse(practicalCase.Id, practicalCase.Title, practicalCase.Statement, practicalCase.EstimatedMinutes));
        return TypedResults.Created($"/api/v1/quizzes/{attempt.Id}", response);
    }
}
