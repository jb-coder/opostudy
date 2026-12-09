using System.Globalization;

using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.Stats;

namespace OpoStudy.Mobile.Core.StudyPlans;

/// <summary>User-facing texts (Spanish) of the study plan: Home card, exam date screen and preparation section of the statistics.</summary>
public static class StudyPlanTexts
{
    public const string CardTitle = "Tu examen";

    public const string Invitation = "¿Cuándo es tu examen? Ponle fecha y te diremos cuánto estudiar cada día.";

    public const string SetDate = "Poner fecha";

    public const string ChangeDate = "Cambiar fecha";

    public const string RemoveDate = "Quitar fecha";

    public const string Save = "Guardar";

    public const string ScreenTitle = "Fecha del examen";

    public const string DatePickerLabel = "Fecha del examen";

    public const string PassedExam = "Tu examen ya pasó. ¿Tienes nueva fecha?";

    public const string ExamToday = "¡Hoy es el examen! Mucha suerte.";

    public const string ExamTomorrow = "El examen es mañana";

    public const string AllSeen = "Ya has visto todas las preguntas: dedica los días que quedan a repasar las falladas.";

    public const string RemoveTitle = "Quitar fecha";

    public const string RemoveMessage = "Se borrará la fecha de tu examen y dejarás de ver la cuenta atrás.";

    public const string RemoveConfirm = "Quitar";

    public const string Cancel = "Cancelar";

    public const string PreparationSection = "Preparación";

    public const string ShowFewer = "Ver menos";

    /// <summary>Days by default of the date picker when no date is saved.</summary>
    public const int DefaultDaysAhead = 90;

    /// <summary>Furthest date the exam can be set (days after today); the same limit as the server.</summary>
    public const int MaxDaysAhead = 1095;

    /// <summary>Topics shown in the preparation list before "see all".</summary>
    public const int CollapsedTopicCount = 5;

    private static CultureInfo Culture => StatsTexts.Culture;

    /// <summary>Countdown text. <c>null</c> when there is no date.</summary>
    public static string? Countdown(int? daysLeft) => daysLeft switch
    {
        null => null,
        < 0 => PassedExam,
        0 => ExamToday,
        1 => ExamTomorrow,
        var days => string.Create(Culture, $"Faltan {days} días"),
    };

    /// <summary>Suggested daily goal sentence. <c>null</c> when there is none (no date, exam today or passed).</summary>
    public static string? Goal(StudyPlanResponse plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.SuggestedDailyGoal is not { } suggested)
        {
            return null;
        }

        if (suggested <= 0)
        {
            return AllSeen;
        }

        var text = string.Create(Culture, $"Para ver las {plan.PendingQuestionCount} preguntas pendientes a tiempo: unas {suggested} al día.");
        return suggested > plan.DailyGoal
            ? string.Create(Culture, $"{text} Tu objetivo actual es {plan.DailyGoal}: puedes subirlo en Ajustes.")
            : text;
    }

    /// <summary>Name of a readiness level (the enum name sent by the API).</summary>
    public static string LevelName(string readiness) => readiness switch
    {
        "NotStarted" => "Sin empezar",
        "Low" => "Baja",
        "Medium" => "Media",
        "High" => "Alta",
        _ => "Sin empezar",
    };

    /// <summary><c>Cobertura: 29 % (2 de 7 preguntas vistas)</c>.</summary>
    public static string Coverage(StudyPlanResponse plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return string.Create(Culture, $"Cobertura: {plan.CoveragePercent} % ({plan.SeenQuestionCount} de {plan.AvailableQuestionCount} preguntas vistas)");
    }

    /// <summary><c>Preparación: 21 %</c>.</summary>
    public static string Readiness(StudyPlanResponse plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return string.Create(Culture, $"Preparación: {plan.ReadinessPercent} %");
    }

    /// <summary><c>Tema 3 · La Constitución</c>.</summary>
    public static string TopicName(TopicReadinessResponse topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        return string.Create(Culture, $"Tema {topic.Number} · {StripNumber(topic.Title)}");
    }

    /// <summary><c>2/4 vistas</c>.</summary>
    public static string TopicSeen(TopicReadinessResponse topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        return string.Create(Culture, $"{topic.SeenQuestionCount}/{topic.AvailableQuestionCount} vistas");
    }

    public static string ShowAll(int count) => string.Create(Culture, $"Ver todos ({count})");

    /// <summary>Content titles start with "Tema N." (see the statistics); the number is shown separately.</summary>
    private static string StripNumber(string title)
    {
        var dot = title.IndexOf('.', StringComparison.Ordinal);
        return title.StartsWith("Tema ", StringComparison.Ordinal) && dot is > 0 and < 12 ? title[(dot + 1)..].Trim() : title;
    }
}
