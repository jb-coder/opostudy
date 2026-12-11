using System.Globalization;
using System.Text;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>Turns text into the words the offline search compares: no accents, lower case, split by anything that is not a letter or a digit.</summary>
public static class SearchTextNormalizer
{
    /// <summary>The normalized words of the text, in order and with repetitions; empty for null or blank text.</summary>
    public static IReadOnlyList<string> Words(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                current.Append(char.ToLowerInvariant(c));
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words;
    }

    /// <summary>The normalized words joined by single spaces.</summary>
    public static string Normalize(string? text) => string.Join(' ', Words(text));
}
