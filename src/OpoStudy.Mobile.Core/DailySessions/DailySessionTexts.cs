using System.Globalization;

using OpoStudy.Contracts.DailySessions;

namespace OpoStudy.Mobile.Core.DailySessions;

/// <summary>User-facing texts (Spanish) of the "Estudiar hoy" card on Home. Pure formatting, no state.</summary>
public static class DailySessionTexts
{
    public const string CardTitle = "Estudiar hoy";

    public const string StartButton = "Empezar";

    public const string GoalMet = "Objetivo de hoy cumplido. Puedes hacer otra sesión.";

    private static CultureInfo Culture => CultureInfo.InvariantCulture;

    /// <summary>"1 pregunta" / "{n} preguntas".</summary>
    public static string QuestionCount(int count) =>
        count == 1 ? "1 pregunta" : string.Create(Culture, $"{count} preguntas");

    /// <summary>
    /// Breakdown with the categories above zero, separated by " · " (<c>12 repasos · 5 falladas · 8 nuevas · 3 de refuerzo</c>).
    /// Empty when there are none.
    /// </summary>
    public static string Breakdown(DailySessionResponse session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return string.Join(" · ", Parts(session));
    }

    /// <summary>
    /// Sentence for the screen reader: <c>Estudiar hoy: 28 preguntas. 12 repasos, 5 falladas, 8 nuevas y 3 de refuerzo.</c>
    /// Adds the goal-met line when the goal is already met.
    /// </summary>
    public static string Description(DailySessionResponse session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var text = string.Create(Culture, $"{CardTitle}: {QuestionCount(session.QuestionCount)}.");
        var parts = Parts(session);
        if (parts.Count > 0)
        {
            var list = parts.Count == 1 ? parts[0] : string.Create(Culture, $"{string.Join(", ", parts.Take(parts.Count - 1))} y {parts[^1]}");
            text = string.Create(Culture, $"{text} {list}.");
        }

        return session.GoalMetToday ? string.Create(Culture, $"{text} {GoalMet}") : text;
    }

    private static List<string> Parts(DailySessionResponse session)
    {
        var parts = new List<string>(4);
        Add(parts, session.DueCount, "repaso", "repasos");
        Add(parts, session.MistakeCount, "fallada", "falladas");
        Add(parts, session.UnseenCount, "nueva", "nuevas");
        if (session.PracticeCount > 0)
        {
            parts.Add(string.Create(Culture, $"{session.PracticeCount} de refuerzo"));
        }

        return parts;
    }

    private static void Add(List<string> parts, int count, string singular, string plural)
    {
        if (count > 0)
        {
            parts.Add(string.Create(Culture, $"{count} {(count == 1 ? singular : plural)}"));
        }
    }
}
