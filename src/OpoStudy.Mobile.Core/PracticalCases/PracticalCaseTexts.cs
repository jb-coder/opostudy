using System.Globalization;

using OpoStudy.Contracts.Gradings;

namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>User-facing texts (Spanish) and formats of the practical case screens.</summary>
public static class PracticalCaseTexts
{
    public const string NeedsConnection = "Los supuestos prácticos necesitan conexión";

    public const string OtherSection = "Otros supuestos";

    public const string NoCases = "Aún no hay supuestos para esta oposición";

    public const string DraftMark = "Borrador";

    public const string Saved = "Guardado en el dispositivo";

    public const string SubmitOffline = "No hay conexión. Tu respuesta está guardada en el dispositivo; envíala cuando vuelvas a tener red.";

    public const string StatusQueued = "En cola. Empezará en unos segundos.";

    public const string StatusProcessing = "Corrigiendo tu supuesto… Suele tardar menos de un minuto.";

    public const string StatusRetrying = "El corrector no respondía. Lo reintentaremos en unos minutos.";

    public const string SubmittedForGrading = "Supuesto enviado a corrección.";

    public const string StatusCompleted = "¡Corrección lista!";

    public const string GoalMet = "¡Objetivo del día cumplido!";

    public const string CriterionComplete = "Completo";

    public const string CriterionNone = "Sin puntos";

    public const string CriterionPartial = "Parcial";

    public const string BlankAnswer = "(En blanco)";

    public const string StatementBlock = "Enunciado";

    public const string AnswerBlock = "Tu respuesta";

    public const string ModelAnswerBlock = "Respuesta modelo";

    /// <summary>Opens the editor of the case empty (the "Reintentar" button is the one that fills it with the previous answers).</summary>
    public const string RepeatCase = "Empezar de cero";

    public const string ChangeCaption = "frente al intento anterior";

    public const string StartOverTitle = "¿Empezar de cero?";

    public const string StartOverMessage = "Tienes un borrador de este supuesto. Si empiezas de cero, se borrará.";

    public const string StartOverAccept = "Empezar de cero";

    public const string StartOverCancel = "Cancelar";

    /// <summary>Text of a difference of zero next to the "=" sign (the sign alone would read "= =").</summary>
    public const string Same = "Igual";

    public const string Retry = "Reintentar";

    public const string RetryHint = "Abre el editor con las respuestas de esta corrección para mejorarlas";

    public const string RetryReplaceTitle = "¿Sustituir el borrador?";

    public const string RetryReplaceMessage = "Ya tienes un borrador de este supuesto. ¿Sustituirlo por las respuestas de esta corrección?";

    public const string RetryReplaceAccept = "Sustituir";

    public const string RetryReplaceCancel = "Conservar borrador";

    public const string NoXpForScore = "Sin XP por la nota: el XP solo premia superar tu mejor nota en este supuesto";

    public const string MyGradings = "Mis correcciones";

    public const string NoGradings = "Aún no has enviado ningún supuesto";

    public const string LoadingGradings = "Cargando correcciones…";

    public const string MyGradingsDetail = "Historial de supuestos corregidos";

    public const string PendingGradingDetail = "Toca para ver el estado";

    public const string LoadMore = "Cargar más";

    public const string HistoryInProgress = "En curso";

    public const string HistoryFailed = "No corregida";

    public const string FailedNotCounted = "Esta corrección no cuenta en tu cuota.";

    public const string ProviderUnavailable = "El corrector no está disponible ahora mismo.";

    public const string FailedGeneric = "No se ha podido corregir tu supuesto.";

    public const string PollOffline = "Sin conexión. Seguimos intentándolo…";

    public const string InProgressHint = "Puedes salir: la corrección sigue en el servidor. Mira el estado desde la lista de supuestos.";

    public const string ResetTime = "Reiniciar tiempo";

    public const string ResetTimeTitle = "¿Reiniciar el tiempo?";

    public const string ResetTimeMessage = "El tiempo empleado volverá a cero.";

    public const string FiveMinutesLeft = "Quedan 5 minutos.";

    public const string TimeUp = "Se acabó el tiempo.";

    public const string TimeUpNotice = "Se acabó el tiempo. Puedes seguir escribiendo y enviar cuando quieras.";

    public const string TimeUpNoticeTest = "Se acabó el tiempo. Puedes seguir respondiendo cuando quieras.";

    public const string ProviderUnavailableCode = "grading.provider_unavailable";

    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("es-ES");

    public static string Quota(GradingQuotaResponse quota)
    {
        ArgumentNullException.ThrowIfNull(quota);
        return quota.Remaining <= 0
            ? $"Has agotado tus {quota.Limit} correcciones de este mes"
            : $"Te quedan {quota.Remaining} de {quota.Limit} correcciones este mes";
    }

    public static string QuotaResets(GradingQuotaResponse quota)
    {
        ArgumentNullException.ThrowIfNull(quota);
        return $"Se renuevan el {quota.ResetsAt.ToLocalTime().ToString("d 'de' MMMM", Culture)}";
    }

    public static string QuotaShort(GradingQuotaResponse quota)
    {
        ArgumentNullException.ThrowIfNull(quota);
        return $"{quota.Remaining}/{quota.Limit} este mes";
    }

    public static string CaseDetails(int partCount, int maxPoints, int estimatedMinutes) =>
        $"{partCount} apartados · {maxPoints} puntos · ~{estimatedMinutes} min";

    public static string TestCaseDetails(int questionCount, int estimatedMinutes) =>
        $"Tipo test · {questionCount} {(questionCount == 1 ? "pregunta" : "preguntas")} · ~{estimatedMinutes} min";

    public static string CaseHeader(int estimatedMinutes, int maxPoints) => $"~{estimatedMinutes} min · {maxPoints} puntos";

    public static string PartTitle(int order, int maxPoints) => $"Apartado {order + 1} · {maxPoints} puntos";

    public static string CharacterCount(int length) => $"{length} / {PracticalCaseLimits.AnswerMaxLength}";

    public static string CharacterCountNearLimit(int length) =>
        $"{CharacterCount(length)} · Te quedan {PracticalCaseLimits.AnswerMaxLength - length}";

    public static string DraftRecovered(DateTimeOffset savedAt) =>
        $"Borrador recuperado ({savedAt.ToLocalTime().ToString("d MMM HH:mm", Culture)})";

    public static string InProgressCard(string caseTitle) => $"Corrección en curso: {caseTitle}";

    public static string Submitted(DateTimeOffset submittedAt) =>
        $"Enviado {submittedAt.ToLocalTime().ToString("d MMM HH:mm", Culture)}";

    /// <summary>A score or points value with the Spanish decimal comma and no trailing zeros (<c>25</c>, <c>18,5</c>).</summary>
    public static string Points(decimal value) => value.ToString("0.##", Culture);

    public static string Score(decimal? score, int maxPoints) => $"{Points(score ?? 0)} / {maxPoints} puntos";

    public static string ScoreAlert(decimal? score, int maxPoints, int? xpEarned = null)
    {
        var text = $"Has sacado {Points(score ?? 0)} de {maxPoints} puntos.";
        return xpEarned is > 0 ? $"{text} {Xp(xpEarned.Value)}." : text;
    }

    /// <summary>Points over their maximum, e.g. <c>18,5 / 25</c>.</summary>
    public static string Ratio(decimal value, int max) => $"{Points(value)} / {max}";

    /// <summary>
    /// "Antes: 14,5 / 25 · Ahora: 18 / 25 (+3,5)"; without the difference when the maximum points changed.
    /// <c>null</c> when the previous grading has no score.
    /// </summary>
    public static string? Comparison(decimal? previousScore, int previousMaxPoints, decimal? score, int maxPoints)
    {
        if (previousScore is not { } before)
        {
            return null;
        }

        var now = score ?? 0;
        var line = $"Antes: {Ratio(before, previousMaxPoints)} · Ahora: {Ratio(now, maxPoints)}";
        return previousMaxPoints == maxPoints ? $"{line} ({SignedPoints(now - before)})" : line;
    }

    /// <summary>A signed difference with the Spanish decimal comma: <c>+3,5</c>, <c>−0,5</c> (real minus sign) or <c>=</c> when there is none.</summary>
    public static string SignedPoints(decimal difference) =>
        difference > 0 ? "+" + Points(difference) : difference < 0 ? "\u2212" + Points(-difference) : "=";

    /// <summary>What the screen reader says about a difference: <c>sube 1 punto</c>, <c>baja 0,5 puntos</c>, <c>igual</c>.</summary>
    public static string DifferenceDescription(decimal difference)
    {
        var amount = Math.Abs(difference);
        var unit = amount == 1 ? "punto" : "puntos";
        return difference switch
        {
            > 0 => $"sube {Points(amount)}\u00A0{unit}",
            < 0 => $"baja {Points(amount)}\u00A0{unit}",
            _ => "igual",
        };
    }

    public static string Xp(int xp) => $"+{xp} XP";

    public static string PartResult(int order, decimal? score, int maxPoints) =>
        $"Apartado {order + 1} · {Points(score ?? 0)} / {maxPoints} puntos";

    public static string HistoryDate(DateTimeOffset submittedAt) =>
        submittedAt.ToLocalTime().ToString("d MMM yyyy, HH:mm", Culture);

    public static string HistoryScore(decimal? score, int maxPoints) => $"{Points(score ?? 0)} / {maxPoints} puntos";

    public static string Failure(string? failureCode) => failureCode == ProviderUnavailableCode ? ProviderUnavailable : FailedGeneric;

    public static string ConfirmSubmitMessage(GradingQuotaResponse? quota, int blankParts)
    {
        var usage = quota is null
            ? "Usarás 1 de tus correcciones de este mes."
            : $"Usarás 1 de tus {quota.Remaining} correcciones restantes de este mes.";
        var blanks = blankParts switch
        {
            <= 0 => "Los apartados en blanco puntúan 0.",
            1 => "Hay 1 apartado en blanco y puntuará 0.",
            _ => $"Hay {blankParts} apartados en blanco y puntuarán 0.",
        };
        return $"{usage} {blanks}";
    }

    // ---- Countdown ----

    public static string CountdownLabel(int estimatedMinutes) => $"Cuenta atrás de {Minutes(estimatedMinutes)}";

    /// <summary>The clock: <c>mm:ss</c> (<c>h:mm:ss</c> from one hour) while there is time, <c>+mm:ss</c> once it is over.</summary>
    public static string ClockText(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero)
        {
            return "+" + ClockDigits((int)Math.Floor(-remaining.TotalSeconds));
        }

        return ClockDigits((int)Math.Ceiling(remaining.TotalSeconds));
    }

    private static string ClockDigits(int totalSeconds)
    {
        var seconds = Math.Max(0, totalSeconds);
        var hours = seconds / 3600;
        var minutes = seconds % 3600 / 60;
        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{seconds % 60:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{seconds % 60:00}");
    }

    /// <summary>What the screen reader says about the clock; it only changes when the minute does.</summary>
    public static string ClockDescription(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero)
        {
            var over = (int)Math.Floor(-remaining.TotalMinutes);
            return over switch
            {
                < 1 => "Se acabó el tiempo",
                1 => "Llevas 1\u00A0minuto de más",
                _ => $"Llevas {over}\u00A0minutos de más",
            };
        }

        var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
        return minutes == 1 ? "Queda 1\u00A0minuto" : $"Quedan {minutes}\u00A0minutos";
    }

    /// <summary>A duration in whole minutes: <c>menos de 1 min</c>, <c>48 min</c>, <c>1 h 12 min</c>, <c>2 h</c>.</summary>
    public static string Duration(TimeSpan time)
    {
        var totalMinutes = (int)Math.Floor(Math.Max(0, time.TotalMinutes));
        if (totalMinutes < 1)
        {
            return "menos de 1\u00A0min";
        }

        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        if (hours == 0)
        {
            return Minutes(minutes);
        }

        return minutes == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}\u00A0h")
            : string.Create(CultureInfo.InvariantCulture, $"{hours}\u00A0h {Minutes(minutes)}");
    }

    /// <summary>
    /// The line of the time spent: <c>Tiempo empleado: 1 h 12 min de 90 min</c>, with <c>(22 min de más)</c> when over.
    /// Without an estimated duration (zero or less) only the time spent is shown.
    /// </summary>
    public static string TimeSpentLine(TimeSpan spent, int estimatedMinutes)
    {
        if (estimatedMinutes <= 0)
        {
            return $"Tiempo empleado: {Duration(spent)}";
        }

        var estimated = TimeSpan.FromMinutes(estimatedMinutes);
        var line = $"Tiempo empleado: {Duration(spent)} de {Minutes(estimatedMinutes)}";
        var over = spent - estimated;
        return over >= TimeSpan.FromMinutes(1) ? $"{line} ({Duration(over)} de más)" : line;
    }

    private static string Minutes(int minutes) => string.Create(CultureInfo.InvariantCulture, $"{minutes}\u00A0min");
}