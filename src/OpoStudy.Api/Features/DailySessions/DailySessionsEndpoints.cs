using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Quizzes;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.DailySessions;

internal static class DailySessionsEndpoints
{
    public static RouteGroupBuilder MapDailySessionsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me/exams/{examId:guid}/daily-session", GetDailySession)
            .WithName("GetDailySession")
            .WithTags("DailySessions")
            .WithSummary("Vista previa de la sesión «Estudiar hoy»: tamaño, desglose y preguntas, sin respuestas")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        api.MapPost("/me/exams/{examId:guid}/daily-session", CreateDailySession)
            .WithName("CreateDailySession")
            .WithTags("DailySessions")
            .WithSummary("Crea el test de la sesión «Estudiar hoy», con las preguntas por orden de prioridad")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization();

        return api;
    }

    private static async Task<Results<Ok<DailySessionResponse>, ProblemHttpResult>> GetDailySession(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var today = user.TodayAt(timeProvider.GetUtcNow());
        return TypedResults.Ok(await DailySessionQueries.PreviewAsync(db, user, examId, today, cancellationToken));
    }

    private static async Task<Results<Created<QuizResponse>, ProblemHttpResult>> CreateDailySession(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var now = timeProvider.GetUtcNow();
        var (plan, _, _) = await DailySessionQueries.ComposeAsync(db, user, examId, user.TodayAt(now), cancellationToken);
        if (plan.Items.Count == 0)
        {
            return DomainErrors.Problem(DomainErrors.DailySessionNoQuestions);
        }

        return await QuizzesEndpoints.PersistNewQuizAsync(
            db, user.Id, examId, null, QuizMode.DailySession, [.. plan.Items.Select(i => i.QuestionId)], now, cancellationToken);
    }
}
