namespace OpoStudy.Mobile.Core.Content;

/// <summary>Texts and checks of the link from a question to the text of its legal source.</summary>
public static class SourceLinkTexts
{
    /// <summary>Hosts a source link may open. Copy of the domain list (Mobile.Core does not reference Domain); a test keeps them equal.</summary>
    public static readonly IReadOnlyList<string> AllowedHosts = ["www.boe.es", "eur-lex.europa.eu"];

    public const string Hint = "Abre el artículo en el navegador";

    public const string OpenFailedTitle = "Enlace";

    public const string OpenFailed = "No se ha podido abrir el enlace.";

    /// <summary>The button text: «Ver en el BOE» or «Ver en EUR-Lex». Empty when the URL is not a valid source link.</summary>
    public static string Label(string? url) =>
        TryGetUri(url, out var uri) && uri.Host == "eur-lex.europa.eu" ? "Ver en EUR-Lex"
        : TryGetUri(url, out _) ? "Ver en el BOE"
        : string.Empty;

    public static string Description(string? url) => $"{Label(url)}, enlace externo";

    /// <summary>Only absolute https URIs without credentials and with an allowed host can be opened.</summary>
    public static bool TryGetUri(string? url, out Uri uri)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(parsed.UserInfo)
            && AllowedHosts.Contains(parsed.Host, StringComparer.Ordinal))
        {
            uri = parsed;
            return true;
        }

        uri = null!;
        return false;
    }
}
