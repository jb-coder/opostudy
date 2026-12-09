namespace OpoStudy.Mobile.Core.QuizHistory;

/// <summary>User-facing texts (Spanish) of the quiz history screen. Pure formatting, no state.</summary>
public static class QuizHistoryTexts
{
    public const string Title = "Historial de tests";

    public const string OpenHistory = "Ver historial de tests";

    public const string Loading = "Cargando tests…";

    public const string Empty = "Aún no has empezado ningún test.";

    public const string TakeQuiz = "Hacer un test";

    public const string NeedsConnection = "El historial de tests necesita conexión";

    public const string Retry = "Reintentar";

    public const string RetryHint = "Vuelve a cargar el historial de tests";

    public const string LoadMore = "Cargar más";

    public const string Finished = "Terminado";

    public static string InProgress(int answered, int total) => $"En curso · {answered} de {total} respondidas";
}
