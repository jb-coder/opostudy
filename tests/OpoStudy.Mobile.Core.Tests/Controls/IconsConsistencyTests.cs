using System.Globalization;
using System.Text.RegularExpressions;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Controls;

public sealed class IconsConsistencyTests
{
    [Fact]
    public void IconsClass_Codepoints_MatchFontSubsetList()
    {
        var root = FindRepoRoot();
        var listed = ReadListedCodepoints(Path.Combine(root, "tools", "fonts", "icons.txt"));
        var declared = ReadDeclaredCodepoints(Path.Combine(root, "src", "OpoStudy.Mobile", "Resources", "Icons.cs"));

        listed.ShouldNotBeEmpty();
        declared.OrderBy(c => c).ShouldBe(listed.OrderBy(c => c));
    }

    private static HashSet<int> ReadListedCodepoints(string path)
    {
        var set = new HashSet<int>();
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var match = Regex.Match(line, @"^U\+([0-9A-Fa-f]{4,6})\b");
            match.Success.ShouldBeTrue($"Unexpected line in icons.txt: '{line}'");
            set.Add(int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        return set;
    }

    // Icons.cs stores each glyph as a literal private-use character (or, equivalently, as a \uXXXX escape) inside a string constant.
    private static HashSet<int> ReadDeclaredCodepoints(string path)
    {
        var text = File.ReadAllText(path);
        var set = new HashSet<int>();

        foreach (Match m in Regex.Matches(text, @"\\u([0-9A-Fa-f]{4})"))
        {
            set.Add(int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        foreach (var ch in text)
        {
            if (ch is >= '' and <= '')
            {
                set.Add(ch);
            }
        }

        return set;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "OpoStudy.Backend.slnf")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root (OpoStudy.Backend.slnf) not found.");
    }
}
