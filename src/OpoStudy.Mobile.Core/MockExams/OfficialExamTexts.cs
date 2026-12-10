using System.Globalization;

using OpoStudy.Contracts.OfficialExams;

namespace OpoStudy.Mobile.Core.MockExams;

/// <summary>Texts and number formats of the official exams (list, exam and result). Pure formatting, no state.</summary>
public static class OfficialExamTexts
{
    public const string SectionTitle = "Exámenes oficiales";

    public const string SectionDescription = "Las preguntas, el orden, el tiempo y la penalización del examen real.";

    public const string NotDoneYet = "Aún no lo has hecho";

    public const string LoadingExams = "Cargando exámenes oficiales…";

    public const string Passed = "Apto";

    public const string NotPassed = "No apto";

    public const string SourcesTitle = "Fuente del examen";

    public const string OutdatedIntro = "La norma ha cambiado desde este examen.";

    public const string SourceOpenFailed = "No se ha podido abrir el enlace.";

    public const string SourceOpensInBrowser = "Se abre en el navegador";

    private static CultureInfo Culture => MockExamTexts.Culture;

    /// <summary>A score with always two decimals ("69,60"): the exam grades to hundredths.</summary>
    public static string Score(decimal value) => value.ToString("0.00", Culture);

    /// <summary>"69,60 / 120".</summary>
    public static string ScoreLine(decimal score, decimal maxScore) => $"{Score(score)} / {MockExamTexts.Number(maxScore)}";

    /// <summary>The value of a correct answer, up to four decimals: it is not rounded ("1,2", "1,25", "0,8333").</summary>
    public static string Value(decimal value) => value.ToString("0.####", Culture);

    /// <summary>"22 de febrero de 2025".</summary>
    public static string LongDate(DateOnly date) => date.ToString("d 'de' MMMM 'de' yyyy", Culture);

    public static string Subtitle(string organization, DateOnly heldOn) => $"{organization} · {LongDate(heldOn)}";

    public static string Details(int questionCount, int reserveCount, int durationMinutes, decimal maxScore)
    {
        var questions = reserveCount > 0
            ? $"{questionCount} preguntas + {reserveCount} de reserva"
            : $"{questionCount} preguntas";
        return $"{questions} · {durationMinutes} minutos · sobre {MockExamTexts.Number(maxScore)}";
    }

    /// <summary>What a wrong answer costs: 3 is a third of a correct answer, 0 nothing.</summary>
    public static string Penalty(int divisor) => divisor switch
    {
        0 => "Los fallos no restan",
        2 => "Cada fallo resta la mitad de un acierto",
        3 => "Cada fallo resta un tercio de un acierto",
        4 => "Cada fallo resta un cuarto de un acierto",
        _ => $"Cada fallo resta 1/{divisor} de un acierto",
    };

    /// <summary>One line when every part penalizes the same; otherwise one line per part.</summary>
    public static IReadOnlyList<string> PenaltyLines(IReadOnlyList<OfficialExamPartResponse> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        if (parts.Count == 0)
        {
            return [];
        }

        if (parts.Select(p => p.PenaltyDivisor).Distinct().Count() == 1)
        {
            return [Penalty(parts[0].PenaltyDivisor)];
        }

        return [.. parts.OrderBy(p => p.Number).Select(p => $"{p.Title}: {char.ToLowerInvariant(Penalty(p.PenaltyDivisor)[0])}{Penalty(p.PenaltyDivisor)[1..]}")];
    }

    public static string PassRequirement(decimal passScore, bool hasPartMinimums) =>
        hasPartMinimums
            ? $"Para aprobar: {MockExamTexts.Number(passScore)} y el mínimo de cada parte"
            : $"Para aprobar: {MockExamTexts.Number(passScore)}";

    public static string BestAttempt(OfficialExamBestAttemptResponse? best, decimal maxScore) =>
        best is null
            ? NotDoneYet
            : $"Mejor nota: {ScoreLine(best.Score, maxScore)} · {(best.Passed ? Passed : NotPassed)}";

    public static string StartConfirmation(int minutes, int questions, int reserves) =>
        reserves > 0
            ? $"Tendrás {minutes} minutos para {questions} preguntas y {reserves} de reserva. Al acabar el tiempo se entrega solo."
            : $"Tendrás {minutes} minutos para {questions} preguntas. Al acabar el tiempo se entrega solo.";

    public static string QuestionHeader(int number, bool isReserve) => isReserve ? $"Pregunta {number} · Reserva" : $"Pregunta {number}";

    public static string QuestionAccessibility(int number, bool isReserve) => isReserve ? $"Pregunta {number}, de reserva" : $"Pregunta {number}";

    public static string Position(int position, int total) => $"Posición {position} de {total}";

    public static string CaseState(string title, bool expanded) => $"{title}, {(expanded ? "desplegado" : "plegado")}";

    public static string IndexQuestionDescription(int number, bool isReserve, string status, bool current)
    {
        var label = isReserve ? $"Pregunta {number}, de reserva" : $"Pregunta {number}";
        return current ? $"{label}, {status}, actual" : $"{label}, {status}";
    }

    public static string Outcome(string outcome) => outcome switch
    {
        "Correct" => "Acertada",
        "Incorrect" => "Fallada",
        "Annulled" => "Anulada · no cuenta",
        "UnusedReserve" => "Reserva no usada · no cuenta",
        _ => "En blanco",
    };

    public static string Outdated(string note) => $"{OutdatedIntro} {note}";

    /// <summary>"Primera parte (teórica): 54,00 / 90 (mínimo 36) · 50 aciertos · 15 fallos · 10 en blanco".</summary>
    public static string PartSummary(OfficialExamPartResultResponse part)
    {
        ArgumentNullException.ThrowIfNull(part);

        var minimum = part.PassScore is { } min ? $" (mínimo {MockExamTexts.Number(min)})" : string.Empty;
        return $"{part.Title}: {ScoreLine(part.Score, part.MaxScore)}{minimum} · {MockExamTexts.Breakdown(part.CorrectCount, part.IncorrectCount, part.BlankCount)}";
    }

    /// <summary>"1,2 × (50 − 15 / 3) = 54,00"; without penalty "1,2 × 50 = 60,00".</summary>
    public static string PartCalculation(OfficialExamPartResultResponse part)
    {
        ArgumentNullException.ThrowIfNull(part);

        var value = Value(part.ValuePerCorrect);
        var inner = part.PenaltyDivisor == 0
            ? part.CorrectCount.ToString(Culture)
            : $"({part.CorrectCount.ToString(Culture)} − {part.IncorrectCount.ToString(Culture)} / {part.PenaltyDivisor.ToString(Culture)})";
        return $"{value} × {inner} = {Score(part.Score)}";
    }

    /// <summary>The minimum of a part in words, so it is not only the color of the row: null when the part has none.</summary>
    public static string? PartMinimumState(OfficialExamPartResultResponse part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return part.PassScore is null
            ? null
            : part.Passed ? "Mínimo superado" : "Por debajo del mínimo";
    }

    /// <summary>Why the exam is not passed: a part under its minimum, or the total under the pass score. Empty when passed.</summary>
    public static string NotPassedReason(OfficialExamResultResponse result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Passed)
        {
            return string.Empty;
        }

        var reasons = result.Parts
            .Where(p => p is { PassScore: not null, Passed: false })
            .OrderBy(p => p.Number)
            .Select(p => $"No llegas al mínimo de la {PartName(p.Number)} ({MockExamTexts.Number(p.PassScore!.Value)})")
            .ToList();
        if (result.Score < result.PassScore)
        {
            reasons.Add($"No llegas a la nota para aprobar ({MockExamTexts.Number(result.PassScore)})");
        }

        // One reason per line: several sentences joined with "; " read as run-on text.
        return string.Join(Environment.NewLine, reasons);
    }

    public static string PartName(int number) => number switch
    {
        1 => "primera parte",
        2 => "segunda parte",
        3 => "tercera parte",
        4 => "cuarta parte",
        5 => "quinta parte",
        _ => $"parte {number}",
    };
}