using System.Globalization;

using OpoStudy.Mobile.Core.Reminders;

namespace OpoStudy.Mobile.Core.Widgets;

/// <summary>What the study widget shows. When <see cref="SignedIn"/> is false only the description is meaningful.</summary>
public sealed record StudyWidgetContent(
    bool SignedIn,
    string Streak,
    string Goal,
    bool GoalMet,
    string Reviews,
    string ReviewsLabel,
    string Description)
{
    public const string SignedOutText = "Abre OpoStudy para empezar";

    private const string SignedOutDescription = "OpoStudy. Toca para abrir la app.";

    private const string Dash = "—";

    /// <summary>Pure rules that turn the local snapshots into the widget texts.</summary>
    public static StudyWidgetContent For(ReminderSnapshot? progress, DueReviewsSnapshot? due, DateOnly today)
    {
        if (progress is null)
        {
            return new StudyWidgetContent(false, Dash, Dash, false, Dash, "repasos", SignedOutDescription);
        }

        int streak;
        int answered;
        bool goalMet;
        if (progress.Date == today)
        {
            streak = progress.CurrentStreak;
            answered = progress.AnsweredToday;
            goalMet = progress.GoalMetToday;
        }
        else
        {
            // Yesterday's goal met keeps the streak alive for today; anything else breaks it.
            streak = progress.Date == today.AddDays(-1) && progress.GoalMetToday && progress.CurrentStreak > 0
                ? progress.CurrentStreak
                : 0;
            answered = 0;
            goalMet = false;
        }

        var goal = goalMet ? "Hecho" : Format($"{answered}/{progress.DailyGoal}");
        var todayDue = due is not null && due.Date == today ? due.Count : (int?)null;
        var reviews = todayDue is { } n ? Format($"{n}") : Dash;
        var reviewsLabel = todayDue == 1 ? "repaso" : "repasos";
        return new StudyWidgetContent(true, Format($"{streak} {(streak == 1 ? "día" : "días")}"), goal, goalMet, reviews, reviewsLabel, Describe(streak, goalMet, answered, progress.DailyGoal, todayDue));
    }

    private static string Describe(int streak, bool goalMet, int answered, int dailyGoal, int? dueCount)
    {
        var parts = new List<string>
        {
            Format($"Racha de {streak} {(streak == 1 ? "día" : "días")}."),
            goalMet
                ? "Objetivo de hoy cumplido."
                : Format($"Objetivo de hoy: {answered} de {dailyGoal} preguntas."),
        };
        if (dueCount is { } count)
        {
            parts.Add(count switch
            {
                0 => "Sin repasos pendientes.",
                1 => "1 repaso pendiente.",
                _ => Format($"{count} repasos pendientes."),
            });
        }

        parts.Add("Toca para estudiar hoy.");
        return string.Join(' ', parts);
    }

    private static string Format(FormattableString text) => string.Create(CultureInfo.InvariantCulture, $"{text}");
}
