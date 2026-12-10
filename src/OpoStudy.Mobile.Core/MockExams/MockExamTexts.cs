using System.Globalization;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Mobile.Core.Stats;

namespace OpoStudy.Mobile.Core.MockExams;

/// <summary>Texts and number formats of the mock exam screens. Pure formatting, no state.</summary>
public static class MockExamTexts
{
    public const string ScreenTitle = "Simulacro de examen";

    public const string NeedsConnection = "Necesitas conexión para hacer un simulacro.";

    public const string Empty = "Esta oposición aún no tiene simulacros.";

    public const string TimeUp = "Tiempo agotado. Entregando el simulacro.";

    public const string TimeLow = "Quedan menos de 5 minutos";

    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Number as the user reads it: comma decimal, up to two decimals, no trailing zeros ("12,73", "20").</summary>
    public static string Number(decimal value) => value.ToString("0.##", Culture);

    /// <summary>Value stored in the preferences (culture independent).</summary>
    public static string StoredNumber(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public static string Details(ExamExerciseResponse exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        return $"{exercise.QuestionCount} preguntas · {exercise.DurationMinutes} minutos · sobre {Number(exercise.MaxScore)} puntos";
    }

    public static string Penalty(decimal ratio) => ratio switch
    {
        0m => "Los fallos no restan",
        0.5m => "Cada fallo resta la mitad de un acierto",
        _ => $"Cada fallo resta {Number(ratio)} de un acierto",
    };

    public static string NotEnoughQuestions(int available, int required) =>
        $"Aún no hay preguntas suficientes ({available} de {required})";

    public static string StartConfirmation(int minutes, int questions) =>
        $"Tendrás {minutes} minutos para {questions} preguntas. Al acabar el tiempo se entrega solo.";

    /// <summary>"mm:ss" (minutes are not wrapped into hours: an exercise can last up to 240 minutes).</summary>
    public static string Clock(TimeSpan time)
    {
        var seconds = (int)Math.Max(0, Math.Ceiling(time.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60:00}:{seconds % 60:00}");
    }

    /// <summary>What the screen reader says about the time left; it changes once a minute, not every second.</summary>
    public static string RemainingDescription(TimeSpan remaining)
    {
        if (remaining <= TimeSpan.Zero)
        {
            return "Tiempo agotado";
        }

        if (remaining < TimeSpan.FromMinutes(1))
        {
            return "Queda menos de un minuto";
        }

        // Exact, like the clock: rounding up would say "2 minutos" with 01:12 left.
        var minutes = (int)remaining.TotalMinutes;
        var seconds = remaining.Seconds;
        var verb = minutes == 1 ? "Queda" : "Quedan";
        var minutesText = minutes == 1 ? "1 minuto" : $"{minutes} minutos";
        return seconds switch
        {
            0 => $"{verb} {minutesText}",
            1 => $"{verb} {minutesText} y 1 segundo",
            _ => $"{verb} {minutesText} y {seconds} segundos",
        };
    }

    public static string Announcement(int minutesLeft) =>
        minutesLeft == 1 ? "Queda 1 minuto" : $"Quedan {minutesLeft} minutos";

    /// <summary>Legend of the question index tiles (mock and official exams).</summary>
    public const string IndexLegend = "Rellena: respondida. Con «?»: dudosa. Con marco: pregunta actual.";

    public static string Position(int number, int total) => $"Pregunta {number} de {total}";

    public static string Answered(int answered, int total) =>
        answered == 1 ? $"1 de {total} respondida" : $"{answered} de {total} respondidas";

    public static string SubmitConfirmation(int blanks) => blanks switch
    {
        0 => "¿Entregar el simulacro?",
        1 => "¿Entregar el simulacro? Tienes 1 pregunta en blanco.",
        _ => $"¿Entregar el simulacro? Tienes {blanks} preguntas en blanco.",
    };

    public static string Breakdown(int correct, int incorrect, int blank) =>
        $"{correct} {(correct == 1 ? "acierto" : "aciertos")} · {incorrect} {(incorrect == 1 ? "fallo" : "fallos")} · {blank} en blanco";

    /// <summary>"Dudosas respondidas: 6 (4 bien, 2 mal)"; singular when there is one.</summary>
    public static string UnsureAnswered(int correct, int incorrect)
    {
        var total = correct + incorrect;
        var label = total == 1 ? "Dudosa respondida" : "Dudosas respondidas";
        return $"{label}: {total} ({correct} bien, {incorrect} mal)";
    }

    /// <summary>What risking on the unsure questions did to the score, with 2 decimals in es-ES.</summary>
    public static string RiskEffect(decimal effect) => effect switch
    {
        > 0 => $"Arriesgar en las dudosas te dio +{effect.ToString("0.00", Culture)} puntos",
        < 0 => $"Arriesgar en las dudosas te quitó {(-effect).ToString("0.00", Culture)} puntos",
        _ => "Arriesgar en las dudosas no cambió tu nota",
    };

    public static string NetCalculation(int correct, int incorrect, decimal penaltyRatio)
    {
        var net = correct - (incorrect * penaltyRatio);
        var netText = net < 0 ? $"−{Number(-net)}" : Number(net);
        return $"Netas: {correct} − {incorrect} × {Number(penaltyRatio)} = {netText}";
    }

    public static string ScoreLine(decimal score, decimal maxScore) => $"{Number(score)} / {Number(maxScore)}";

    public static string TimeUsed(TimeSpan used, int durationMinutes) =>
        $"Tiempo: {Clock(used)} de {Clock(TimeSpan.FromMinutes(durationMinutes))}";

    /// <summary><c>Tu ritmo: 48 s por pregunta. Examen: 1 min por pregunta (100 preguntas en 100 min).</c></summary>
    public static string PaceLine(decimal averageSeconds, decimal examSecondsPerQuestion, int questionCount, int durationMinutes) =>
        $"Tu ritmo: {PaceFormat.Duration(averageSeconds)} por pregunta. "
        + $"Examen: {PaceFormat.Duration(examSecondsPerQuestion)} por pregunta ({questionCount} preguntas en {PaceFormat.Minutes(durationMinutes)}).";

    /// <summary>The projection of the whole exam at the user's pace; empty below <see cref="PaceFormat.MinTimedAnswers"/> timed answers.</summary>
    public static string ProjectionLine(decimal averageSeconds, int timedAnswerCount, int questionCount, int durationMinutes)
    {
        if (timedAnswerCount < PaceFormat.MinTimedAnswers)
        {
            return string.Empty;
        }

        var projected = PaceFormat.ProjectedMinutes(averageSeconds, questionCount);
        var spare = durationMinutes - projected;
        var head = $"A este ritmo harías las {questionCount} preguntas en {PaceFormat.Minutes(projected)}";
        return spare switch
        {
            0 => $"{head}: justo a tiempo.",
            > 0 => $"{head}: {(spare == 1 ? "te sobraría" : "te sobrarían")} {PaceFormat.Minutes(spare)}.",
            _ => $"{head}: {(spare == -1 ? "te faltaría" : "te faltarían")} {PaceFormat.Minutes(-spare)}.",
        };
    }

    /// <summary><c>Donde más tardaste: pregunta 12 (2 min 10 s), 40 (1 min 55 s) y 7 (1 min 30 s).</c> The 3 slowest; ties by question number; empty without times.</summary>
    public static string SlowestLine(IEnumerable<(int Number, int TimeSpentMs)> answers)
    {
        ArgumentNullException.ThrowIfNull(answers);

        var slowest = answers
            .OrderByDescending(a => a.TimeSpentMs)
            .ThenBy(a => a.Number)
            .Take(SlowestCount)
            .Select(a => $"{a.Number} ({PaceFormat.Duration(a.TimeSpentMs)})")
            .ToList();
        return slowest.Count switch
        {
            0 => string.Empty,
            1 => $"Donde más tardaste: pregunta {slowest[0]}.",
            _ => $"Donde más tardaste: pregunta {string.Join(", ", slowest.Take(slowest.Count - 1))} y {slowest[^1]}.",
        };
    }

    /// <summary>How many questions «Donde más tardaste» lists.</summary>
    public const int SlowestCount = 3;

    /// <summary><c>Tiempo: 1 min 10 s</c>, in the correction of one question.</summary>
    public static string QuestionTime(int timeSpentMs) => $"Tiempo: {PaceFormat.Duration(timeSpentMs)}";

    public static string Outcome(string outcome) => outcome switch
    {
        "Correct" => "Acertada",
        "Incorrect" => "Fallada",
        _ => "En blanco",
    };
}