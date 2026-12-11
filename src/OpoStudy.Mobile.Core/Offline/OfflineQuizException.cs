namespace OpoStudy.Mobile.Core.Offline;

/// <summary>A quiz cannot be created offline. <see cref="Exception.Message"/> is a user-facing (Spanish) text.</summary>
public sealed class OfflineQuizException : Exception
{
    /// <summary>The same text as the API's <c>quiz.no_questions_available</c>.</summary>
    public const string NoQuestionsAvailable = "No hay preguntas disponibles para este test.";

    public const string NoContentDownloaded = "Sin conexión y sin contenido descargado. Abre una oposición con conexión para poder estudiar sin ella.";

    public const string MistakesNeedConnection = "El repaso de falladas necesita conexión.";

    public const string UnseenNeedsConnection = "Para elegir solo preguntas no vistas sin conexión, abre antes esta pantalla con conexión.";

    public const string DailySessionNeedsConnection = "Para estudiar hoy sin conexión, abre antes Inicio con conexión.";

    /// <summary>The same text as the API's <c>quiz.no_unseen_questions</c>.</summary>
    public const string NoUnseenQuestions = "Ya has respondido todas las preguntas de los temas elegidos.";

    public const string RetakeQuestionsNotCached = "Las preguntas de este test no están en el contenido descargado.";

    /// <summary>The same text as the API's <c>quiz.no_notes</c>.</summary>
    public const string NoNotesAvailable = "No tienes preguntas con nota aquí.";

    public OfflineQuizException(string message)
        : base(message)
    {
    }

    public OfflineQuizException()
        : this(NoQuestionsAvailable)
    {
    }

    public OfflineQuizException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}