using System.Text.Json;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Keeps the content figures published in the README in sync with <c>content/</c>.</summary>
public sealed class ReadmeContentStatsTests
{
    private const string StartMarker = "<!-- content-stats:start -->";
    private const string EndMarker = "<!-- content-stats:end -->";

    [Fact]
    public void Readme_ContentStatsBlock_MatchesContentFolder()
    {
        var root = RepositoryContentTests.FindRepositoryRoot();
        var examsRoot = Path.Combine(root, "content", "exams");

        var topicFiles = Directory.EnumerateFiles(examsRoot, "*.json", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(Path.GetDirectoryName(f)) == "topics")
            .ToList();
        var practicalCases = Directory.EnumerateFiles(examsRoot, "*.json", SearchOption.AllDirectories)
            .Count(f => Path.GetFileName(Path.GetDirectoryName(f)) == "practical-cases");
        var questions = 0;
        foreach (var file in topicFiles)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            questions += document.RootElement.GetProperty("questions").GetArrayLength();
        }

        var expected = string.Join('\n',
            StartMarker,
            "| 📚 Temas | ❓ Preguntas | 🧩 Supuestos prácticos |",
            "|:---:|:---:|:---:|",
            $"| **{topicFiles.Count}** | **{questions}** | **{practicalCases}** |",
            EndMarker);

        var readme = File.ReadAllText(Path.Combine(root, "README.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        var start = readme.IndexOf(StartMarker, StringComparison.Ordinal);
        var end = readme.IndexOf(EndMarker, StringComparison.Ordinal);
        (start >= 0 && end > start).ShouldBeTrue("README.md must contain the content-stats markers.");
        var actual = readme[start..(end + EndMarker.Length)];

        actual.ShouldBe(expected, $"Update README.md with this block:{Environment.NewLine}{expected}");
    }
}
