using System.Globalization;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>User-facing texts (Spanish) and limits of the question search. Pure formatting, no state.</summary>
public static class QuestionSearchTexts
{
    /// <summary>Most results. Copy of <c>Limits.MaxSearchResults</c> (Mobile.Core does not reference Domain).</summary>
    public const int MaxResults = 50;

    /// <summary>Shortest search text. Copy of <c>Limits.MinSearchLength</c>.</summary>
    public const int MinLength = 2;

    /// <summary>Longest search text. Copy of <c>Limits.MaxSearchLength</c>.</summary>
    public const int MaxLength = 100;

    /// <summary>Most questions of a quiz. Copy of <c>Limits.MaxQuestionsPerQuiz</c>.</summary>
    public const int MaxQuizQuestions = 100;

    public const string Title = "Buscar preguntas";

    public const string RowTitle = "Buscar preguntas";

    public const string RowDetail = "Por concepto, en todos los temas";

    public const string RowHint = "Abre el buscador de preguntas";

    public const string Placeholder = "Busca un concepto: silencio administrativo, RAID 5…";

    public const string SearchDescription = "Buscar preguntas";

    public const string Help = "Busca en los enunciados, las respuestas, las aclaraciones y tus notas.";

    public const string TooShort = "Escribe al menos 2 caracteres.";

    public const string Searching = "Buscando…";

    public const string NoCopy = "Sin conexión y sin copia descargada de esta oposición.";

    public const string HasMore = "Se muestran las 50 más relevantes. Afina la búsqueda para ver otras.";

    public const string OfflineResults = "Resultados de la copia sin conexión.";

    public const string StartQuiz = "Hacer test con estos resultados";

    public const string StartQuizHint = "Crea un test con las preguntas encontradas";

    public const string Correct = "Correcta";

    public const string Explanation = "Aclaración";

    public const string LegalReference = "Referencia legal";

    public const string Expanded = "desplegado";

    public const string Collapsed = "plegado";

    public const string ExpandHint = "Toca para ver la respuesta y la aclaración";

    public const string CollapseHint = "Toca para plegar la pregunta";

    /// <summary>"No hay preguntas con «{text}».".</summary>
    public static string NoResults(string text) => $"No hay preguntas con «{text}».";

    /// <summary>"1 pregunta" / "{n} preguntas".</summary>
    public static string QuestionCount(int count) => count == 1
        ? "1 pregunta"
        : string.Create(CultureInfo.InvariantCulture, $"{count} preguntas");

    /// <summary>"Tema {n}. {title}".</summary>
    public static string GroupTitle(int number, string title) => string.Create(CultureInfo.InvariantCulture, $"Tema {number}. {title}");

    /// <summary>What the screen reader says for a result: the statement and whether it is expanded.</summary>
    public static string ItemDescription(string statement, bool isExpanded) =>
        $"{statement}. {(isExpanded ? Expanded : Collapsed)}";
}
