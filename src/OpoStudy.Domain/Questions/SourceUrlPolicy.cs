using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Questions;

/// <summary>Rules for the optional link from a question to the text of its legal source.</summary>
public static class SourceUrlPolicy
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
}
