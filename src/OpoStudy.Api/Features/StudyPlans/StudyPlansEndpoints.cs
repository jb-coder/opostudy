using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.StudyPlans;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.StudyPlans;

internal static class StudyPlansEndpoints
{
    public static RouteGroupBuilder MapStudyPlansEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me/exams/{examId:guid}/study-plan", GetStudyPlan)
            .WithName("GetStudyPlan")
            .WithTags("StudyPlans")
            .WithSummary("Plan de estudio de una oposición: fecha, días que faltan, cobertura, preparación y objetivo diario sugerido")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        api.MapPut("/me/exams/{examId:guid}/exam-date", UpdateExamDate)
            .WithName("UpdateExamDate")
            .WithTags("StudyPlans")
            .WithSummary("Guarda o cambia la fecha del examen y devuelve el plan de estudio")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();

        api.MapDelete("/me/exams/{examId:guid}/exam-date", DeleteExamDate)
            .WithName("DeleteExamDate")
            .WithTags("StudyPlans")
            .WithSummary("Quita la fecha del examen (también si no había ninguna)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        return api;
    }

    private static async Task<Results<Ok<StudyPlanResponse>, ProblemHttpResult>> GetStudyPlan(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        if (!await ExamExistsAsync(db, examId, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var today = user.TodayAt(timeProvider.GetUtcNow());
        return TypedResults.Ok(await StudyPlanQueries.GetAsync(db, user.Id, examId, today, user.DailyGoal, cancellationToken));
    }

    private static async Task<Results<Ok<StudyPlanResponse>, ValidationProblem, ProblemHttpResult>> UpdateExamDate(
        Guid examId,
        UpdateExamDateRequest request,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        if (!await ExamExistsAsync(db, examId, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var now = timeProvider.GetUtcNow();
        var today = user.TodayAt(now);
        if (!ExamDate.IsValid(request.Date, today))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["date"] = ["La fecha del examen debe estar entre hoy y dentro de 3 años."],
            });
        }

        var existing = await db.ExamDates.SingleOrDefaultAsync(d => d.UserId == user.Id && d.ExamId == examId, cancellationToken);
        if (existing is null)
        {
            db.ExamDates.Add(ExamDate.Create(user.Id, examId, request.Date, today, now));
        }
        else
        {
            existing.Reschedule(request.Date, today, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(await StudyPlanQueries.GetAsync(db, user.Id, examId, today, user.DailyGoal, cancellationToken));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteExamDate(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        if (!await ExamExistsAsync(db, examId, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        await db.ExamDates.Where(d => d.UserId == user.Id && d.ExamId == examId).ExecuteDeleteAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static Task<bool> ExamExistsAsync(OpoStudyDbContext db, Guid examId, CancellationToken cancellationToken) =>
        db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken);
}
