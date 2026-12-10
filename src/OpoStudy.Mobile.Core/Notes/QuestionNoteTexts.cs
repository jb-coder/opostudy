using System.Globalization;

namespace OpoStudy.Mobile.Core.Notes;

/// <summary>User-facing texts (Spanish) and limits of the personal notes. Pure formatting, no state.</summary>
public static class QuestionNoteTexts
{
    /// <summary>Longest note. Copy of <c>QuestionNote.MaxTextLength</c> (Mobile.Core does not reference Domain).</summary>
    public const int MaxLength = 1000;

    /// <summary>Most notes per user. Copy of <c>Limits.MaxQuestionNotesPerUser</c>.</summary>
    public const int MaxNotes = 2000;

    /// <summary>Most questions of a quiz. Copy of <c>Limits.MaxQuestionsPerQuiz</c>.</summary>
    public const int MaxQuizQuestions = 100;

    public const string LimitReached = "Has llegado al máximo de 2000 notas.";

    public const string TooLong = "La nota no puede superar los 1000 caracteres.";

    public const string YourNote = "Tu nota";

    public const string EditNote = "Editar nota";

    public const string AddNote = "Añadir nota";

    public const string EditNoteHint = "Abre el editor de la nota de esta pregunta";

    public const string EditorTitle = "Nota";

    public const string EditorStatementLabel = "Pregunta";

    public const string EditorDescription = "Tu nota";

    public const string EditorHint = "Un truco, una regla o una duda sobre esta pregunta";

    public const string Save = "Guardar";

    public const string Delete = "Borrar nota";

    public const string Cancel = "Cancelar";

    public const string DeleteTitle = "¿Borrar la nota?";

    public const string DeleteMessage = "Se borrará la nota de esta pregunta.";

    public const string DeleteAccept = "Borrar";

    public const string DiscardTitle = "¿Descartar los cambios?";

    public const string DiscardMessage = "Perderás lo que has escrito en la nota.";

    public const string DiscardAccept = "Descartar";

    public const string DiscardCancel = "Seguir editando";

    public const string ListTitle = "Mis notas";

    public const string Loading = "Cargando notas…";

    public const string Empty = "Todavía no tienes notas. Añade una al responder una pregunta.";

    public const string StartQuiz = "Hacer un test con mis notas";

    public const string StartQuizHint = "Crea un test con las preguntas de temas en las que tienes una nota";

    public const string NotesWithoutTopic = "Las notas de supuestos y exámenes oficiales no entran en el test.";

    public const string NoNotesYet = "Ninguna todavía";

    public const string OpenListHint = "Abre la lista de tus notas";

    public const string MyNotesRow = "Mis notas";

    /// <summary>"{n}/1000".</summary>
    public static string Counter(int length) => string.Create(CultureInfo.InvariantCulture, $"{length}/{MaxLength}");

    /// <summary>"1 nota" / "{n} notas"; "Ninguna todavía" for 0 (the row of Topics).</summary>
    public static string CountRowText(int count) => count switch
    {
        <= 0 => NoNotesYet,
        1 => "1 nota",
        _ => string.Create(CultureInfo.InvariantCulture, $"{count} notas"),
    };

    /// <summary>"1 pregunta" / "{n} preguntas" (footer of the list).</summary>
    public static string QuestionCount(int count) => count == 1
        ? "1 pregunta"
        : string.Create(CultureInfo.InvariantCulture, $"{count} preguntas");

    /// <summary>What the screen reader says for the editor button of a question: the action and what it is about.</summary>
    public static string ButtonText(bool hasNote) => hasNote ? EditNote : AddNote;
}
