using System.Globalization;

namespace OpoStudy.Mobile.Core.Flashcards;

/// <summary>User-facing texts (Spanish) of the flashcard mode. Pure formatting, no state.</summary>
public static class FlashcardTexts
{
    /// <summary>
    /// Largest deck the API accepts. Copy of <c>Limits.MaxQuestionsPerQuiz</c> (Mobile.Core does not reference Domain).
    /// </summary>
    public const int MaxDeckSize = 100;

    public const string AllTopicsTitle = "Tarjetas: todo el temario";

    public const string BookmarkedTitle = "Tarjetas: preguntas marcadas";

    public const string DueTodayTitle = "Tarjetas: repaso de hoy";

    /// <summary>Random row of Topics with the flashcard mode on.</summary>
    public const string AllTopicsRowTitle = "Tarjetas de todo el temario";

    public const string BookmarkedRowTitle = "Tarjetas de preguntas marcadas";

    public const string AllTopicsRowDetail = "Sin opciones, con preguntas de todos los temas";

    public const string BookmarkedRowDetail = "Sin opciones, con tus preguntas marcadas de todos los temas";

    public const string SwitchLabel = "Modo tarjeta";

    public const string SwitchHint = "Sin opciones: recuerda la respuesta y di si la sabías.";

    public const string NeedsConnection = "El modo tarjeta necesita conexión.";

    public const string RateOffline = "Sin conexión: no se ha guardado. Vuelve a intentarlo.";

    public const string EmptyDeck = "No hay tarjetas para repasar aquí.";

    public const string ShowAnswer = "Mostrar respuesta";

    public const string ShowAnswerHint = "Gira la tarjeta y muestra la respuesta";

    public const string AnswerHeading = "Respuesta";

    public const string Knew = "Lo sabía";

    public const string DidNotKnow = "No lo sabía";

    public const string KnewHint = "Cuenta como acierto en el repaso espaciado";

    public const string DidNotKnowHint = "Cuenta como fallo en el repaso espaciado";

    public const string GoalMet = "¡Objetivo diario cumplido!";

    public const string Finish = "Terminar";

    public const string Retry = "Reintentar";

    public const string RetryHint = "Vuelve a cargar las tarjetas";

    public const string MissingExam = "No se han podido abrir las tarjetas. Vuelve atrás e inténtalo de nuevo.";

    public static string ForTopic(string topicTitle) => $"Tarjetas: {topicTitle}";

    /// <summary>"Tarjeta 3 de 20".</summary>
    public static string Progress(int number, int total) => string.Create(CultureInfo.InvariantCulture, $"Tarjeta {number} de {total}");

    /// <summary>Why questions of the filter are missing from the deck.</summary>
    public static string Excluded(int count) => count == 1
        ? "1 pregunta de este filtro no sirve como tarjeta porque depende de las opciones."
        : string.Create(CultureInfo.InvariantCulture, $"{count} preguntas de este filtro no sirven como tarjeta porque dependen de las opciones.");

    /// <summary>"Lo sabías 7 de 10".</summary>
    public static string Summary(int knew, int total) => string.Create(CultureInfo.InvariantCulture, $"Lo sabías {knew} de {total}");

    /// <summary>Button of the "Estudiar hoy" card: "Repasar 12 pendientes con tarjetas".</summary>
    public static string DueButton(int dueCount) => dueCount == 1
        ? "Repasar 1 pendiente con tarjetas"
        : string.Create(CultureInfo.InvariantCulture, $"Repasar {dueCount} pendientes con tarjetas");

    public const string DueButtonHint = "Abre las preguntas pendientes de repaso como tarjetas, sin opciones";
}