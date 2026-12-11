using System.Globalization;

namespace OpoStudy.Mobile.Core.ReviewSheets;

/// <summary>User-facing texts (Spanish) and formats of the review sheet screens.</summary>
public static class ReviewSheetTexts
{
    public const string NeedsConnection = "Conéctate una vez para descargar las fichas y poder verlas sin conexión";

    public const string NoSheets = "Todavía no hay fichas para esta oposición";

    public const string SheetNotFound = "Esta ficha ya no está disponible. Vuelve a la lista de fichas.";

    public const string LoadFailed = "No se han podido leer las fichas. Inténtalo de nuevo.";

    public const string MissingSheet = "No se ha podido abrir la ficha. Vuelve atrás e inténtalo de nuevo.";

    public static string TopicHeader(int topicNumber) => $"Tema {topicNumber.ToString(CultureInfo.InvariantCulture)}";

    public static string SectionCount(int count) => count == 1 ? "1 sección" : $"{count.ToString(CultureInfo.InvariantCulture)} secciones";

    /// <summary>"Comprobada con el BOE el 11/12/2026".</summary>
    public static string Verified(DateOnly date) =>
        $"Comprobada con el BOE el {date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";

    /// <summary>The text of a source link: «Ver en el BOE», or «Ver en el BOE (2 de 3)» when the sheet has several.</summary>
    public static string SourceLabel(string baseLabel, int number, int count) =>
        count <= 1 ? baseLabel : $"{baseLabel} ({number.ToString(CultureInfo.InvariantCulture)} de {count.ToString(CultureInfo.InvariantCulture)})";
}
