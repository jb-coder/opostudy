using System.Collections.Frozen;

using Microsoft.AspNetCore.Http.HttpResults;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.Users;

namespace OpoStudy.Api.Errors;

/// <summary>Maps stable error codes to HTTP status and a user-facing (Spanish) message that never includes the code.</summary>
internal static class DomainErrors
{
    public const string ExamNotFound = "exam.not_found";
    public const string TopicNotFound = "topic.not_found";
    public const string PracticalCaseNotFound = "practical_case.not_found";
    public const string PracticalCaseNotTest = "practical_case.not_test";
    public const string PracticalCaseNoQuestions = "practical_case.no_questions";
    public const string PracticalCaseNotGradable = "practical_case.not_gradable";
    public const string QuizNotFound = "quiz.not_found";
    public const string MockExamNotFound = "mock_exam.not_found";
    public const string ExerciseNotFound = "exercise.not_found";
    public const string OfficialExamNotFound = "official_exam.not_found";
    public const string OfficialExamUnavailable = "official_exam.unavailable";
    public const string OfficialExamAttemptNotFound = "official_exam_attempt.not_found";
    public const string OfficialExamAttemptNotSubmitted = "official_exam_attempt.not_submitted";
    public const string MockExamNotEnoughQuestions = "mock_exam.not_enough_questions";
    public const string MockExamNotSubmitted = "mock_exam.not_submitted";
    public const string QuizForeignQuestion = "quiz.foreign_question";
    public const string QuizNoQuestionsAvailable = "quiz.no_questions_available";
    public const string QuizRetakeNotAllowed = "quiz.retake_not_allowed";
    public const string QuizNoMistakes = "quiz.no_mistakes";
    public const string QuizNoDueReviews = "quiz.no_due_reviews";
    public const string QuizNoBookmarks = "quiz.no_bookmarks";
    public const string QuizNoNotes = "quiz.no_notes";
    public const string QuestionNoteLimitReached = "question_note.limit_reached";
    public const string QuizNoUnseenQuestions = "quiz.no_unseen_questions";
    public const string DailySessionNoQuestions = "daily_session.no_questions";
    public const string QuestionNotFound = "question.not_found";
    public const string QuestionAlreadyReported = "question.already_reported";
    public const string QuizConcurrentUpdate = "quiz.concurrent_update";
    public const string QuizInvalidQuestions = "quiz.invalid_questions";
    public const string QuizSyncConflict = "quiz.sync_conflict";
    public const string GradingNotFound = "grading.not_found";
    public const string GradingAlreadyPending = "grading.already_pending";
    public const string GradingInvalidAnswerCount = "grading.invalid_answer_count";
    public const string GradingQuotaExceeded = "grading.quota_exceeded";
    public const string GradingAnswersUnchanged = "grading.answers_unchanged";
    public const string FlashcardNotEligible = "flashcard.not_eligible";
    public const string InvalidRequest = "request.invalid";
    public const string ConcurrencyConflict = "concurrency.conflict";

    private const string FallbackMessage = "No se ha podido completar la operación.";

    private static readonly FrozenDictionary<string, (int StatusCode, string Message)> Errors =
        new Dictionary<string, (int StatusCode, string Message)>
        {
            ["quiz.finished"] = (StatusCodes.Status409Conflict, "El test ya está terminado."),
            ["quiz.already_answered"] = (StatusCodes.Status409Conflict, "Ya has respondido a esta pregunta."),
            [MockExamNotSubmitted] = (StatusCodes.Status409Conflict, "El simulacro todavía no se ha entregado."),
            [MockExamNotEnoughQuestions] = (StatusCodes.Status422UnprocessableEntity, "Todavía no hay preguntas suficientes para este simulacro."),
            ["mock_exam.invalid_pass_score"] = (StatusCodes.Status422UnprocessableEntity, "La nota para aprobar debe estar entre 0 y la nota máxima."),
            ["mock_exam.answer_requires_submission"] = (StatusCodes.Status422UnprocessableEntity, "En un simulacro las respuestas se envían todas juntas al entregarlo."),
            ["mock_exam.invalid_question_count"] = (StatusCodes.Status422UnprocessableEntity, "El simulacro no tiene el número de preguntas esperado."),
            ["quiz.not_mock_exam"] = (StatusCodes.Status422UnprocessableEntity, "Este test no es un simulacro."),
            ["quiz.not_official_exam"] = (StatusCodes.Status422UnprocessableEntity, "Este test no es un examen oficial."),
            [OfficialExamUnavailable] = (StatusCodes.Status422UnprocessableEntity, "Este examen no está disponible ahora mismo."),
            [OfficialExamAttemptNotSubmitted] = (StatusCodes.Status409Conflict, "El examen oficial todavía no se ha entregado."),
            [QuizConcurrentUpdate] = (StatusCodes.Status409Conflict, "El test se ha modificado desde otra petición. Vuelve a cargarlo."),
            [QuizSyncConflict] = (StatusCodes.Status409Conflict, "El test no coincide con el guardado en el servidor."),
            [ConcurrencyConflict] = (StatusCodes.Status409Conflict, "Los datos se han modificado desde otra petición. Vuelve a intentarlo."),
            [GradingAlreadyPending] = (StatusCodes.Status409Conflict, "Ya tienes una corrección en curso. Espera a que termine."),
            [GradingQuotaExceeded] = (StatusCodes.Status422UnprocessableEntity, "Has agotado tus correcciones de este mes."),
            [GradingAnswersUnchanged] = (StatusCodes.Status422UnprocessableEntity, "No has cambiado nada respecto a una corrección anterior de este supuesto. Modifica tu respuesta antes de volver a enviarla."),
            [GradingInvalidAnswerCount] = (StatusCodes.Status422UnprocessableEntity, "Hay que enviar una respuesta por apartado."),
            ["grading.invalid_answer"] = (StatusCodes.Status422UnprocessableEntity, $"Cada respuesta puede tener como máximo {Limits.PartAnswer} caracteres."),
            ["grading.empty"] = (StatusCodes.Status422UnprocessableEntity, "Responde al menos un apartado para pedir la corrección."),
            ["grading.case_inactive"] = (StatusCodes.Status422UnprocessableEntity, "El supuesto práctico ya no está disponible."),
            ["streak.freezes_full"] = (StatusCodes.Status422UnprocessableEntity, $"Ya tienes el máximo de {Limits.MaxStreakFreezes} protectores."),
            ["xp.insufficient"] = (StatusCodes.Status422UnprocessableEntity, $"Necesitas {XpRules.StreakFreezePrice} XP disponibles para comprar un protector."),
            [QuizForeignQuestion] = (StatusCodes.Status422UnprocessableEntity, "La pregunta no forma parte de este test."),
            ["quiz.foreign_option"] = (StatusCodes.Status422UnprocessableEntity, "La opción elegida no corresponde a la pregunta."),
            [QuizInvalidQuestions] = (StatusCodes.Status422UnprocessableEntity, "Las preguntas del test no son válidas."),
            [QuizNoQuestionsAvailable] = (StatusCodes.Status422UnprocessableEntity, "No hay preguntas disponibles para este test."),
            [QuizRetakeNotAllowed] = (StatusCodes.Status422UnprocessableEntity, "Este test no se puede repetir."),
            [QuizNoDueReviews] = (StatusCodes.Status422UnprocessableEntity, "No tienes preguntas para repasar hoy."),
            [QuizNoMistakes] = (StatusCodes.Status422UnprocessableEntity, "No tienes preguntas falladas pendientes de repasar aquí."),
            [QuizNoUnseenQuestions] = (StatusCodes.Status422UnprocessableEntity, "Ya has respondido todas las preguntas de los temas elegidos."),
            [DailySessionNoQuestions] = (StatusCodes.Status422UnprocessableEntity, "No hay preguntas disponibles para estudiar hoy."),
            [QuizNoBookmarks] = (StatusCodes.Status422UnprocessableEntity, "No tienes preguntas marcadas aquí."),
            [QuizNoNotes] = (StatusCodes.Status422UnprocessableEntity, "No tienes preguntas con nota aquí."),
            [QuestionNoteLimitReached] = (StatusCodes.Status422UnprocessableEntity, $"Has llegado al máximo de {Limits.MaxQuestionNotesPerUser} notas."),
            [QuestionAlreadyReported] = (StatusCodes.Status409Conflict, "Ya reportaste esta pregunta. La revisaremos pronto."),
            [FlashcardNotEligible] = (StatusCodes.Status400BadRequest, "Esta pregunta no se puede repasar como tarjeta."),
            [QuestionNotFound] = (StatusCodes.Status404NotFound, "La pregunta no existe."),
            ["quiz.invalid_question_count"] = (StatusCodes.Status422UnprocessableEntity, "Un test debe tener entre 1 y 100 preguntas."),
            [ExamNotFound] = (StatusCodes.Status404NotFound, "La oposición no existe."),
            [TopicNotFound] = (StatusCodes.Status404NotFound, "El tema no existe."),
            [QuizNotFound] = (StatusCodes.Status404NotFound, "El test no existe."),
            [MockExamNotFound] = (StatusCodes.Status404NotFound, "El simulacro no existe."),
            [ExerciseNotFound] = (StatusCodes.Status404NotFound, "El ejercicio no existe."),
            [OfficialExamNotFound] = (StatusCodes.Status404NotFound, "El examen oficial no existe."),
            [OfficialExamAttemptNotFound] = (StatusCodes.Status404NotFound, "El intento no existe."),
            [GradingNotFound] = (StatusCodes.Status404NotFound, "La corrección no existe."),
            [PracticalCaseNotTest] = (StatusCodes.Status422UnprocessableEntity, "Este supuesto no es tipo test."),
            [PracticalCaseNoQuestions] = (StatusCodes.Status422UnprocessableEntity, "Este supuesto no tiene preguntas."),
            [PracticalCaseNotGradable] = (StatusCodes.Status422UnprocessableEntity, "Este supuesto es tipo test: se hace como un test, sin corrección."),
            [PracticalCaseNotFound] = (StatusCodes.Status404NotFound, "El supuesto práctico no existe."),
        }.ToFrozenDictionary();

    public static (int StatusCode, string Message) Describe(string code) =>
        Errors.TryGetValue(code, out var error) ? error : (StatusCodes.Status422UnprocessableEntity, FallbackMessage);

    /// <summary>Like <see cref="Problem(string)"/> but with a message that includes data of the request (e.g. the quota limit).</summary>
    public static ProblemHttpResult Problem(string code, string message) =>
        TypedResults.Problem(
            title: message,
            statusCode: Describe(code).StatusCode,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    /// <summary>ProblemDetails with <c>title</c> = user message and the stable <c>code</c> as an extension.</summary>
    public static ProblemHttpResult Problem(string code)
    {
        var (statusCode, message) = Describe(code);
        return TypedResults.Problem(
            title: message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = code });
    }
}