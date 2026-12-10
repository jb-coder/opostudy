using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OpoStudy.Domain.Questions;

/// <summary>
/// Pure rule that decides whether a question works as a flashcard (spec 0068), that is, without its options.
/// It is a heuristic: if a concrete question fails, fix the content or the rule, with its test.
/// </summary>
public static partial class FlashcardEligibility
{
    private static readonly HashSet<string> ReferringAnswers =
    [
        "todas las anteriores",
        "todas son correctas",
        "todas las respuestas son correctas",
        "todas las opciones son correctas",
        "todas las anteriores son correctas",
        "ninguna de las anteriores",
        "ninguna es correcta",
        "ninguna de las respuestas es correcta",
        "ninguna de las anteriores es correcta",
        "ambas son correctas",
        "las dos son correctas",
        "las dos anteriores son correctas",
        "ninguna",
    ];

    private static readonly string[] FalseStatementPhrases =
    [
        "es falsa",
        "es incorrecta",
        "son falsas",
        "son incorrectas",
        "respuesta incorrecta",
        "afirmacion incorrecta",
        "opcion incorrecta",
    ];

    /// <summary>
    /// <c>false</c> if the correct answer refers to the other options (e.g. "todas las anteriores", "a y b")
    /// or the statement asks for the false option or the exception, so the answer alone would be a false claim.
    /// </summary>
    public static bool IsEligible(string statement, string correctOptionText)
    {
        ArgumentNullException.ThrowIfNull(statement);
        ArgumentNullException.ThrowIfNull(correctOptionText);

        return !AnswerReferToOptions(correctOptionText) && !StatementAsksForFalse(statement);
    }

    private static bool AnswerReferToOptions(string answer)
    {
        var normalized = Normalize(answer);
        return ReferringAnswers.Contains(normalized) || OptionLettersOnly().IsMatch(normalized);
    }

    /// <summary>
    /// The statement asks for the false option or the exception: a false-option phrase, a negation in a choice among
    /// "los siguientes" (an emphasised "NO" alone is not enough: "NO podrán ser objeto de…" has a true answer), or an
    /// uppercase exception marker such as "EXCEPTO".
    /// </summary>
    private static bool StatementAsksForFalse(string statement)
    {
        if (UppercaseMarkers().IsMatch(statement))
        {
            return true;
        }

        var normalized = Normalize(statement);
        return FalseStatementPhrases.Any(phrase => normalized.Contains(phrase, StringComparison.Ordinal))
            || (ChoiceAmongFollowing().IsMatch(normalized) && Negation().IsMatch(normalized));
    }

    /// <summary>Lowercase, without accents, with collapsed spaces and without trailing spaces, <c>.</c>, <c>:</c> or <c>;</c>.</summary>
    private static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        var collapsed = Whitespace().Replace(builder.ToString(), " ");
        return collapsed.TrimEnd(' ', '.', ':', ';').TrimStart();
    }

    [GeneratedRegex(@"^(las (respuestas|opciones) )?(ni )?[a-d]\)?(, [a-d]\)?)* (y|e|ni|o) [a-d]\)?( son (correctas|incorrectas|ciertas|falsas))?$", RegexOptions.CultureInvariant)]
    private static partial Regex OptionLettersOnly();

    [GeneratedRegex(@"\b(EXCEPTO|SALVO|INCORRECTA|INCORRECTO|FALSA|FALSO)\b", RegexOptions.CultureInvariant)]
    private static partial Regex UppercaseMarkers();

    [GeneratedRegex(@"\b(de|entre) (los|las) siguientes\b", RegexOptions.CultureInvariant)]
    private static partial Regex ChoiceAmongFollowing();

    [GeneratedRegex(@"\b(no|excepto|salvo|incorrecta|incorrecto|falsa|falso)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Negation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
