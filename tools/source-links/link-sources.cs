// Fills "sourceUrl" in the question files under content/exams/** from the norm in "legalReference" (spec 0061).
//
//   dotnet run tools/source-links/link-sources.cs            writes the changes
//   dotnet run tools/source-links/link-sources.cs -- --dry-run   only reports
//
// The files are edited as text (one line inserted after "legalReference"), never reserialized, so everything else
// stays byte-identical. A question that already has "sourceUrl" is not touched, which makes the script idempotent.
// BOE open data API responses are cached in tools/source-links/.cache (git-ignored); at most one request per second.
#:property PublishAot=false
#:property TreatWarningsAsErrors=false
#:property NoWarn=CA1031;CA1305;CA1307;CA1308;CA1310;CA1852;CA1822

using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

var dryRun = args.Contains("--dry-run");
var repoRoot = FindRepositoryRoot();
var toolDir = Path.Combine(repoRoot, "tools", "source-links");
var cacheDir = Path.Combine(toolDir, ".cache");
Directory.CreateDirectory(cacheDir);

var norms = JsonSerializer.Deserialize<List<Norm>>(File.ReadAllText(Path.Combine(toolDir, "norms.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
var normByPrefix = norms.ToDictionary(n => n.Prefix, StringComparer.Ordinal);
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
http.DefaultRequestHeaders.Add("Accept", "application/json");
http.DefaultRequestHeaders.UserAgent.ParseAdd("opostudy-source-links/1.0");
var lastRequest = DateTime.MinValue;

// Verify every BOE id of the table against the metadata endpoint, so a wrong id is noticed.
var boeIds = norms.Select(n => BoeId(n.Url)).OfType<string>().Distinct().ToList();
var indexes = new Dictionary<string, List<Block>>();
Console.WriteLine("== Norms ==");
foreach (var id in boeIds)
{
    var meta = await GetJsonAsync($"https://www.boe.es/datosabiertos/api/legislacion-consolidada/id/{id}/metadatos");
    var title = meta?.RootElement.GetProperty("data")[0].GetProperty("titulo").GetString() ?? "(NOT FOUND)";
    Console.WriteLine($"{id}  {title}");
    var index = await GetJsonAsync($"https://www.boe.es/datosabiertos/api/legislacion-consolidada/id/{id}/texto/indice");
    indexes[id] = index is null
        ? []
        : [.. index.RootElement.GetProperty("data")[0].GetProperty("bloque").EnumerateArray()
            .Select(b => new Block(b.GetProperty("id").GetString()!, Normalize(b.GetProperty("titulo").GetString() ?? "")))];
}

var withAnchor = 0;
var withoutAnchor = new List<string>();
var unrecognized = new SortedDictionary<string, int>(StringComparer.Ordinal);
var alreadyLinked = 0;
var changedFiles = 0;
var encoding = new UTF8Encoding(false);
var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var legalReferenceLine = new Regex("""^(\s*)"legalReference":\s*("(?:[^"\\]|\\.)*")(,?)$""", RegexOptions.CultureInvariant);

var files = Directory.EnumerateFiles(Path.Combine(repoRoot, "content", "exams"), "*.json", SearchOption.AllDirectories)
    .Where(f => Path.GetFileName(f) != "exam.json")
    .Order(StringComparer.Ordinal);
foreach (var file in files)
{
    var text = encoding.GetString(File.ReadAllBytes(file));
    var lines = text.Split('\n');
    var output = new List<string>(lines.Length + 64);
    var changed = false;
    for (var i = 0; i < lines.Length; i++)
    {
        var line = lines[i];
        output.Add(line);
        var cr = line.EndsWith('\r') ? "\r" : "";
        var match = legalReferenceLine.Match(line.TrimEnd('\r'));
        if (!match.Success)
        {
            continue;
        }

        if (i + 1 < lines.Length && lines[i + 1].TrimStart().StartsWith("\"sourceUrl\"", StringComparison.Ordinal))
        {
            alreadyLinked++;
            continue;
        }

        var reference = JsonSerializer.Deserialize<string>(match.Groups[2].Value)!;
        var prefix = reference.Split(',')[0].Trim();
        if (!normByPrefix.TryGetValue(prefix, out var norm))
        {
            unrecognized[prefix] = unrecognized.GetValueOrDefault(prefix) + 1;
            continue;
        }

        var (url, anchored, note) = BuildUrl(norm, reference);
        if (anchored)
        {
            withAnchor++;
        }
        else
        {
            withoutAnchor.Add($"{Path.GetFileName(file)}: '{reference}' -> {note}");
        }

        var indent = match.Groups[1].Value;
        var sourceUrl = JsonSerializer.Serialize(url, jsonOptions);
        if (match.Groups[3].Value == ",")
        {
            output.Add($"{indent}\"sourceUrl\": {sourceUrl},{cr}");
        }
        else
        {
            output[^1] = line.TrimEnd('\r') + "," + cr;
            output.Add($"{indent}\"sourceUrl\": {sourceUrl}{cr}");
        }

        changed = true;
    }

    if (changed)
    {
        changedFiles++;
        if (!dryRun)
        {
            File.WriteAllBytes(file, encoding.GetBytes(string.Join('\n', output)));
        }
    }
}

Console.WriteLine();
Console.WriteLine("== Report ==");
Console.WriteLine($"Mode: {(dryRun ? "dry run (nothing written)" : "written")}; files changed: {changedFiles}");
Console.WriteLine($"Linked with anchor: {withAnchor}");
Console.WriteLine($"Linked without anchor: {withoutAnchor.Count}");
Console.WriteLine($"Already had sourceUrl (untouched): {alreadyLinked}");
Console.WriteLine($"Without a recognized norm (no link): {unrecognized.Values.Sum()} questions, {unrecognized.Count} prefixes");
Console.WriteLine();
Console.WriteLine("-- Without anchor --");
foreach (var item in withoutAnchor)
{
    Console.WriteLine("  " + item);
}

Console.WriteLine();
Console.WriteLine("-- Unrecognized prefixes (count) --");
foreach (var (prefix, count) in unrecognized.OrderByDescending(p => p.Value))
{
    Console.WriteLine($"  {count,3}  {prefix}");
}

return 0;

(string Url, bool Anchored, string Note) BuildUrl(Norm norm, string reference)
{
    var id = BoeId(norm.Url);
    if (id is null)
    {
        return (norm.Url, false, "EUR-Lex: no anchors");
    }

    // Only the first norm of the reference ("; " separates norms) and the part after the norm name.
    var segment = reference.Split(';')[0];
    var comma = segment.IndexOf(',');
    var rest = comma < 0 ? "" : segment[(comma + 1)..];

    var candidates = Candidates(rest, out var failure);
    if (candidates.Count == 0)
    {
        return (norm.Url, false, failure);
    }

    // A few norms title their blocks "Art 54" instead of "Artículo 54".
    candidates = [.. candidates, .. candidates.Where(c => c.StartsWith("Artículo ", StringComparison.Ordinal)).Select(c => "Art " + c[9..])];
    var blocks = indexes[id];
    foreach (var candidate in candidates)
    {
        var block = blocks.FirstOrDefault(b => TitleMatches(b.Title, candidate));
        if (block is not null)
        {
            return ($"{norm.Url}#{block.Id}", true, "");
        }
    }

    return (norm.Url, false, $"no block titled '{candidates[0]}' in the index");
}

static List<string> Candidates(string rest, out string failure)
{
    failure = "no article, annex or provision cited";
    var text = Normalize(rest);

    if (Regex.IsMatch(text, @"\barts\.", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase))
    {
        failure = "several articles";
        return [];
    }

    var article = Regex.Match(
        text,
        @"\bart(?:\.|ículo)\s*(?<n>\d+)(?:\s+(?<suffix>bis|ter|quater|quinquies|sexies|septies|octies|nonies|decies))?(?:\s+(?<letter>[a-z])(?=[.\s,;)]|$))?(?<after>\s*(?:,|\by\b|\be\b|\ba\b|-|–)\s*\d+)?",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    if (article.Success)
    {
        if (article.Groups["after"].Success)
        {
            failure = "several articles";
            return [];
        }

        var number = article.Groups["n"].Value;
        var suffix = article.Groups["suffix"].Success ? " " + article.Groups["suffix"].Value : "";
        var candidates = new List<string>();
        if (article.Groups["letter"].Success && suffix.Length > 0)
        {
            candidates.Add($"Artículo {number}{suffix} {article.Groups["letter"].Value}");
        }

        candidates.Add($"Artículo {number}{suffix}");
        return candidates;
    }

    if (Regex.IsMatch(text, @"\bart(?:\.|ículo)\s*único", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase))
    {
        return ["Artículo único"];
    }

    var provision = Regex.Match(
        text,
        @"\bdisposici[oó]n\s+(?<kind>adicional|transitoria|derogatoria|final)\s+(?<ord>\p{L}+)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    if (provision.Success)
    {
        return [$"Disposición {provision.Groups["kind"].Value.ToLowerInvariant()} {provision.Groups["ord"].Value.ToLowerInvariant()}"];
    }

    var annex = Regex.Match(text, @"\banexo\s+(?<n>[IVXLC]+)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    if (annex.Success)
    {
        return [$"ANEXO {annex.Groups["n"].Value.ToUpperInvariant()}"];
    }

    var section = Regex.Match(
        text,
        @"\bapartado\s+(?<ord>primero|segundo|tercero|cuarto|quinto|sexto|séptimo|octavo|noveno|décimo)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    if (section.Success)
    {
        var ordinal = section.Groups["ord"].Value;
        return [char.ToUpperInvariant(ordinal[0]) + ordinal[1..].ToLowerInvariant()];
    }

    return [];
}

static bool TitleMatches(string title, string candidate)
{
    if (!title.StartsWith(candidate, StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    // "Artículo 92" must not match "Artículo 92 bis" nor "Artículo 920".
    return title.Length == candidate.Length || title[candidate.Length] is '.' or ':';
}

static string Normalize(string value) =>
    Regex.Replace(value.Replace(' ', ' ').Replace('º', 'º'), @"\s+", " ").Trim();

static string? BoeId(string url) =>
    Regex.Match(url, @"[?&]id=(BOE-[A-Z]-\d{4}-\d+)").Groups[1] is { Success: true } g ? g.Value : null;

async Task<JsonDocument?> GetJsonAsync(string url)
{
    var cachePath = Path.Combine(cacheDir, Regex.Replace(url, @"[^A-Za-z0-9]+", "_") + ".json");
    if (!File.Exists(cachePath))
    {
        var wait = TimeSpan.FromSeconds(1) - (DateTime.UtcNow - lastRequest);
        if (wait > TimeSpan.Zero)
        {
            await Task.Delay(wait);
        }

        using var response = await http.GetAsync(url);
        lastRequest = DateTime.UtcNow;
        if (!response.IsSuccessStatusCode)
        {
            Console.Error.WriteLine($"HTTP {(int)response.StatusCode} for {url}");
            return null;
        }

        await File.WriteAllBytesAsync(cachePath, await response.Content.ReadAsByteArrayAsync());
    }

    return JsonDocument.Parse(await File.ReadAllBytesAsync(cachePath));
}

static string FindRepositoryRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "content", "exams")))
    {
        dir = dir.Parent;
    }

    return dir?.FullName ?? throw new InvalidOperationException("Run the script from inside the repository.");
}

internal sealed record Norm(string Prefix, string Url);

internal sealed record Block(string Id, string Title);