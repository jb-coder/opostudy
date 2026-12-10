using System.Globalization;

using OpoStudy.Mobile.Core.Offline;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>User-facing texts of the saved configurations of the custom quiz screen.</summary>
public static class SavedQuizSetupTexts
{
    public const string SectionTitle = "Configuraciones guardadas";

    public const string SaveButton = "Guardar configuración";

    public const string SaveTitle = "Guardar configuración";

    public const string SaveMessage = "Ponle un nombre para repetirla con un toque.";

    public const string NamePlaceholder = "Ej.: Bloque II sin ver";

    public const string Save = "Guardar";

    public const string Cancel = "Cancelar";

    public const string Saved = "Configuración guardada";

    public const string Rename = "Renombrar";

    public const string RenameTitle = "Renombrar configuración";

    public const string RenameMessage = "Escribe el nuevo nombre.";

    public const string Delete = "Borrar";

    public const string DeleteTitle = "Borrar configuración";

    public const string TopicsGone = "Los temas de esta configuración ya no existen.";

    public const string MoreOptions = "Más";

    public const string WholeExam = "Toda la oposición";

    public static string DeleteMessage(string name) => $"¿Borrar «{name}»?";

    public static string MoreOptionsOf(string name) => $"Más opciones de {name}";

    /// <summary>E.g. "3 temas · Solo no vistas · 20 preguntas".</summary>
    public static string Detail(SavedQuizSetup setup, string filterLabel)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var topics = setup.TopicIds switch
        {
            null => WholeExam,
            { Count: 1 } => "1 tema",
            var ids => string.Create(CultureInfo.InvariantCulture, $"{ids.Count} temas"),
        };
        var questions = setup.QuestionCount == 1
            ? "1 pregunta"
            : string.Create(CultureInfo.InvariantCulture, $"{setup.QuestionCount} preguntas");
        return $"{topics} · {filterLabel} · {questions}";
    }
}