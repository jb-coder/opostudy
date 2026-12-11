using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Errors;
using OpoStudy.Api.Features.Progress;
using OpoStudy.Api.Features.Quizzes;
using OpoStudy.Api.Features.Users;
using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.OfficialExams;

internal static class OfficialExamsEndpoints
{
    public static RouteGroupBuilder MapOfficialExamsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/exams/{examId:guid}/official-exams", ListOfficialExams)
            .WithName("ListOfficialExams")
            .WithTags("OfficialExams")
            .WithSummary("Lista los exámenes oficiales de una oposición con el mejor intento del usuario")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/official-exams/{officialExamId:guid}/attempts", StartAttempt)
            .WithName("StartOfficialExamAttempt")
            .WithTags("OfficialExams")
            .WithSummary("Empieza un intento de un examen oficial, sin revelar las respuestas")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/official-exam-attempts/{attemptId:guid}/submission", SubmitAttempt)
            .WithName("SubmitOfficialExamAttempt")
            .WithTags("OfficialExams")
            .WithSummary("Entrega el examen oficial con las preguntas respondidas y devuelve la nota")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapGet("/official-exam-attempts/{attemptId:guid}/result", GetResult)
            .WithName("GetOfficialExamResult")
            .WithTags("OfficialExams")
            .WithSummary("Lee el resultado de un examen oficial entregado")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return api;
    }

    private static async Task<Results<Ok<IReadOnlyList<OfficialExamSummaryResponse>>, ProblemHttpResult>> ListOfficialExams(
        Guid examId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await db.Exams.AnyAsync(e => e.Id == examId && e.IsActive, cancellationToken))
        {
            return DomainErrors.Problem(DomainErrors.ExamNotFound);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);
        var userId = user.Id;

        var officialExams = await db.OfficialExams
            .AsNoTracking()
            .Where(e => e.ExamId == examId && e.IsActive)
            .OrderByDescending(e => e.HeldOn)
            .ThenBy(e => e.Title)
            .ToListAsync(cancellationToken);
        var ids = officialExams.Select(e => e.Id).ToList();

        var attempts = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId
                && a.Mode == QuizMode.OfficialExam
                && a.FinishedAt != null
                && a.OfficialExamId != null
                && ids.Contains(a.OfficialExamId.Value))
            .Select(a => new { a.Id, OfficialExamId = a.OfficialExamId!.Value, a.Score, a.OfficialExamPassed, a.FinishedAt })
            .ToListAsync(cancellationToken);
        var attemptsByExam = attempts.ToLookup(a => a.OfficialExamId);

        IReadOnlyList<OfficialExamSummaryResponse> summaries =
        [
            .. officialExams.Select(exam =>
            {
                var submitted = attemptsByExam[exam.Id].ToList();
                var best = submitted
                    .OrderByDescending(a => a.Score)
                    .ThenByDescending(a => a.FinishedAt)
                    .FirstOrDefault();
                return new OfficialExamSummaryResponse(
                    exam.Id,
                    exam.Title,
                    exam.Organization,
                    exam.CallReference,
                    exam.HeldOn,
                    exam.Parts.Sum(p => p.OrdinaryCount),
                    exam.Questions.Count(q => q.IsReserve),
                    exam.DurationMinutes,
                    exam.MaxScore,
                    exam.PassScore,
                    [.. exam.Parts.OrderBy(p => p.Number).Select(ToPartResponse)],
                    [.. exam.Sources.Select(ToSourceResponse)],
                    best is null
                        ? null
                        : new OfficialExamBestAttemptResponse(best.Id, best.Score ?? 0m, best.OfficialExamPassed == true, best.FinishedAt!.Value),
                    submitted.Count);
            }),
        ];
        return TypedResults.Ok(summaries);
    }

    private static async Task<Results<Created<OfficialExamAttemptResponse>, ProblemHttpResult>> StartAttempt(
        Guid officialExamId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var exam = await db.OfficialExams
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == officialExamId && e.IsActive, cancellationToken);
        if (exam is null)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamNotFound);
        }

        var questionIds = exam.Questions.Select(q => q.QuestionId).ToList();
        var questions = await LoadQuestionsAsync(db, questionIds, cancellationToken);
        if (questionIds.Count == 0 || questionIds.Any(id => !questions.TryGetValue(id, out var question) || !question.IsActive))
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamUnavailable);
        }

        var attempt = QuizAttempt.CreateOfficialExam(user.Id, exam, timeProvider.GetUtcNow());
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        var placements = exam.Questions.ToDictionary(q => q.QuestionId);
        var response = new OfficialExamAttemptResponse(
            attempt.Id,
            exam.Id,
            exam.Title,
            attempt.StartedAt,
            attempt.DeadlineAt!.Value,
            exam.DurationMinutes,
            exam.MaxScore,
            exam.PassScore,
            [.. exam.Parts.OrderBy(p => p.Number).Select(ToPartResponse)],
            [.. exam.Cases.Select(ToCaseResponse)],
            [.. attempt.Answers.Select(a => ToQuestionResponse(placements[a.QuestionId], questions[a.QuestionId], a.Order))]);
        return TypedResults.Created($"/api/v1/official-exam-attempts/{attempt.Id}/result", response);
    }

    private static async Task<Results<Ok<SubmitOfficialExamResponse>, ValidationProblem, ProblemHttpResult>> SubmitAttempt(
        Guid attemptId,
        SubmitMockExamRequest request,
        CurrentUserService currentUser,
        ProgressRecorder progress,
        OpoStudyDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var answers = request.Answers;
        var errors = new Dictionary<string, string[]>();
        if (answers is null)
        {
            errors["answers"] = ["Las respuestas son obligatorias."];
        }
        else if (answers.Count > Limits.MaxOfficialExamQuestions)
        {
            errors["answers"] = [$"No puede haber más de {Limits.MaxOfficialExamQuestions} respuestas."];
        }
        else if (answers.Any(a => a is null || a.QuestionId == Guid.Empty || a.OptionId == Guid.Empty)
            || answers.Select(a => a.QuestionId).Distinct().Count() != answers.Count)
        {
            errors["answers"] = ["Las respuestas deben tener pregunta y opción, y no repetir la pregunta."];
        }

        Dictionary<Guid, AnswerConfidence> confidences = [];
        if (errors.Count == 0 && !ConfidenceParser.TryBuildMap(answers!, out confidences))
        {
            errors["confidence"] = [ConfidenceParser.ErrorMessage];
        }

        Dictionary<Guid, int> timesSpentMs = [];
        if (errors.Count == 0 && !TimeSpentValidator.TryBuildMap(answers!, out timesSpentMs))
        {
            errors["timeSpentMs"] = [TimeSpentValidator.ErrorMessage];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var attempt = await db.QuizAttempts
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == user.Id && a.Mode == QuizMode.OfficialExam, cancellationToken);
        if (attempt?.OfficialExamId is not { } officialExamId)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamAttemptNotFound);
        }

        var exam = await db.OfficialExams.AsNoTracking().FirstOrDefaultAsync(e => e.Id == officialExamId, cancellationToken);
        if (exam is null)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamAttemptNotFound);
        }

        var questions = await LoadQuestionsAsync(db, [.. attempt.Answers.Select(a => a.QuestionId)], cancellationToken);
        var selections = answers!.ToDictionary(a => a.QuestionId, a => a.OptionId);

        // Domain rule violations (foreign question or option, already submitted) and concurrency conflicts
        // are translated by DomainRuleExceptionHandler.
        var now = timeProvider.GetUtcNow();
        var submitted = attempt.SubmitOfficialExam(exam, [.. questions.Values], selections, now, confidences, timesSpentMs);

        // Only the questions that count give progress; the questions of an official exam are not part of the spaced review.
        var xpGained = 0;
        foreach (var item in submitted)
        {
            var recorded = await progress.RecordAnswerAsync(
                user, item.QuestionId, item.IsCorrect, now, confidences.TryGetValue(item.QuestionId, out var confidence) ? confidence : null, cancellationToken, scheduleReview: false);
            xpGained += recorded.Xp.Gained;
        }

        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new SubmitOfficialExamResponse(BuildResult(attempt, exam, questions), xpGained));
    }

    private static async Task<Results<Ok<OfficialExamResultResponse>, ProblemHttpResult>> GetResult(
        Guid attemptId,
        CurrentUserService currentUser,
        OpoStudyDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await currentUser.GetOrCreateAsync(cancellationToken);

        var attempt = await db.QuizAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == user.Id && a.Mode == QuizMode.OfficialExam, cancellationToken);
        if (attempt?.OfficialExamId is not { } officialExamId)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamAttemptNotFound);
        }

        if (!attempt.IsFinished)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamAttemptNotSubmitted);
        }

        // The result is recalculated with the current exam, so an annulment corrected after the attempt shows up.
        var exam = await db.OfficialExams.AsNoTracking().FirstOrDefaultAsync(e => e.Id == officialExamId, cancellationToken);
        if (exam is null)
        {
            return DomainErrors.Problem(DomainErrors.OfficialExamAttemptNotFound);
        }

        var questions = await LoadQuestionsAsync(db, [.. attempt.Answers.Select(a => a.QuestionId)], cancellationToken);
        return TypedResults.Ok(BuildResult(attempt, exam, questions));
    }

    // Questions of an attempt always exist (the importer deactivates, never deletes); inactive ones are loaded on purpose.
    private static async Task<Dictionary<Guid, Question>> LoadQuestionsAsync(
        OpoStudyDbContext db,
        List<Guid> questionIds,
        CancellationToken cancellationToken) =>
        await db.Questions
            .AsNoTracking()
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, cancellationToken);

    private static OfficialExamPartResponse ToPartResponse(OfficialExamPart part) =>
        new(part.Number, part.Title, part.OrdinaryCount, part.MaxScore, part.PassScore, part.PenaltyDivisor);

    private static OfficialExamSourceResponse ToSourceResponse(OfficialExamSource source) => new(source.Label, source.Url);

    private static OfficialExamCaseResponse ToCaseResponse(OfficialExamCase item) => new(item.Code, item.Title, item.Statement);

    private static List<QuizOptionResponse> ToOptions(Question question) =>
        [.. question.Options.Select(o => new QuizOptionResponse(o.Id, o.Order, o.Text))];

    private static OfficialExamQuestionResponse ToQuestionResponse(OfficialExamQuestion placement, Question question, int order) =>
        new(question.Id, order, placement.Number, placement.PartNumber, placement.IsReserve, placement.CaseCode, question.Statement, ToOptions(question));

    private static OfficialExamResultResponse BuildResult(QuizAttempt attempt, OfficialExam exam, Dictionary<Guid, Question> questions)
    {
        var outcomes = attempt.Answers
            .Where(a => a.IsAnswered)
            .ToDictionary(a => a.QuestionId, a => a.IsCorrect == true);
        var score = OfficialExamScoring.Calculate(exam, outcomes);
        var evaluable = exam.EvaluableQuestionIds().ToHashSet();
        var placements = exam.Questions.ToDictionary(q => q.QuestionId);

        var items = new List<OfficialExamResultItem>();
        foreach (var answer in attempt.Answers)
        {
            if (!placements.TryGetValue(answer.QuestionId, out var placement))
            {
                continue;
            }

            var question = questions[answer.QuestionId];
            var outcome = (placement.IsAnnulled, evaluable.Contains(answer.QuestionId), answer.IsCorrect) switch
            {
                (true, _, _) => "Annulled",
                (_, false, _) => "UnusedReserve",
                (_, _, true) => "Correct",
                (_, _, false) => "Incorrect",
                _ => "Blank",
            };
            items.Add(new OfficialExamResultItem(
                question.Id,
                answer.Order,
                placement.Number,
                placement.PartNumber,
                placement.IsReserve,
                placement.CaseCode,
                question.Statement,
                ToOptions(question),
                answer.SelectedOptionId,
                question.CorrectOption.Id,
                outcome,
                question.Explanation,
                question.LegalReference,
                placement.OutdatedNote,
                question.SourceUrl,
                question.SourceChangedOn));
        }

        return new OfficialExamResultResponse(
            attempt.Id,
            exam.Id,
            exam.Title,
            attempt.StartedAt,
            attempt.FinishedAt!.Value,
            attempt.IsSubmittedLate,
            score.Total,
            exam.MaxScore,
            exam.PassScore,
            score.Passed,
            [.. score.Parts.Select(p => new OfficialExamPartResultResponse(
                p.Number,
                p.Title,
                p.EvaluableCount,
                p.Correct,
                p.Incorrect,
                p.Blank,
                p.ValuePerCorrect,
                p.PenaltyDivisor,
                p.Score,
                p.MaxScore,
                p.PassScore,
                p.Passed))],
            [.. exam.Cases.Select(ToCaseResponse)],
            [.. exam.Sources.Select(ToSourceResponse)],
            items);
    }
}
