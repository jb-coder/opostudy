using System.Text.RegularExpressions;

using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Questions;

/// <summary>Rules for the optional link from a question to the text of its legal source.</summary>
public static partial class SourceUrlPolicy
{
    /// <summary>Hosts a source link may point to (exact match).</summary>
    public static readonly IReadOnlyList<string> AllowedHosts = ["www.boe.es", "eur-lex.europa.eu"];

    /// <summary>Returns <c>null</c> for a blank value, the trimmed URL when valid, and throws otherwise.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var url = value.Trim();
        if (url.Length > Limits.SourceUrl
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !AllowedHosts.Contains(uri.Host, StringComparer.Ordinal))
        {
            throw new DomainRuleException(
                "question.invalid_source_url",
                $"El enlace a la fuente debe ser una URL https de {string.Join(" o ", AllowedHosts)} de como mucho {Limits.SourceUrl} caracteres.");
        }

        return url;
    }

    /// <summary>
    /// Extracts the BOE norm id (<c>?id=BOE-A-…</c>) and the optional block anchor (<c>#a9</c>) of a consolidated
    /// legislation link. Returns <c>false</c> for any other URL (EUR-Lex, other BOE pages, malformed ids).
    /// </summary>
    public static bool TryParseBoeSource(string? url, out string normId, out string? blockId)
    {
        normId = string.Empty;
        blockId = null;
        if (string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || uri.Host != "www.boe.es"
            || uri.AbsolutePath != "/buscar/act.php")
        {
            return false;
        }

        string? id = null;
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts[0] == "id" && parts.Length == 2)
            {
                id = Uri.UnescapeDataString(parts[1]);
                break;
            }
        }

        if (!IsBoeNormId(id))
        {
            return false;
        }

        var fragment = uri.Fragment.TrimStart('#');
        if (fragment.Length > Limits.LegalNormBlockId)
        {
            return false;
        }

        normId = id!;
        blockId = fragment.Length == 0 ? null : fragment;
        return true;
    }

    /// <summary>True for a BOE consolidated legislation id such as <c>BOE-A-2015-10565</c>.</summary>
    public static bool IsBoeNormId(string? value) =>
        value is { Length: <= Limits.LegalNormId } && BoeNormIdRegex().IsMatch(value);

    [GeneratedRegex(@"\ABOE-A-\d{4}-\d+\z", RegexOptions.CultureInvariant)]
    private static partial Regex BoeNormIdRegex();
}