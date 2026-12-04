using System.Globalization;
using System.Text.RegularExpressions;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Controls;

public sealed class IconsConsistencyTests
{
    private const int PrivateUseFirst = 0xE000;
    private const int PrivateUseLast = 0xF8FF;

    [Fact]
    public void IconsClass_Codepoints_MatchFontSubsetList()
    {
        var root = FindRepoRoot();
        var listed = ReadListedCodepoints(Path.Combine(root, "tools", "fonts", "icons.txt"));
        var declared = ReadDeclaredCodepoints(IconsPath(root));

        listed.ShouldNotBeEmpty();
        declared.OrderBy(c => c).ShouldBe(listed.OrderBy(c => c));
    }

    [Fact]
    public void IconsClass_Source_HasNoLiteralPrivateUseCharacters()
    {
        // Glyphs must be written as \uXXXX escapes: literal private-use characters are invisible in reviews.
        var literals = File.ReadAllText(IconsPath(FindRepoRoot()))
            .Where(c => c >= PrivateUseFirst && c <= PrivateUseLast)
            .Select(c => ((int)c).ToString("X4", CultureInfo.InvariantCulture));

        literals.ShouldBeEmpty();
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

    // Only the glyph constants count, e.g. public const string Home = "";
    private static HashSet<int> ReadDeclaredCodepoints(string path) =>
        Regex.Matches(File.ReadAllText(path), @"public const string \w+ = ""\\u([0-9A-Fa-f]{4})"";")
            .Select(m => int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture))
            .ToHashSet();

    private static string IconsPath(string root) =>
        Path.Combine(root, "src", "OpoStudy.Mobile", "Resources", "Icons.cs");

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