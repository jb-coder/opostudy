namespace OpoStudy.Domain.Gradings;

/// <summary>Pure rules to compare the answers of two gradings of the same case.</summary>
public static class GradingAnswers
{
    /// <summary>
    /// Whether both lists have the same number of parts and every part is equal once normalized:
    /// leading and trailing whitespace removed and <c>\r\n</c> turned into <c>\n</c>, then ordinal comparison.
    /// </summary>
    public static bool AreSame(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!string.Equals(Normalize(a[i]), Normalize(b[i]), StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string Normalize(string? text) => (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
}
