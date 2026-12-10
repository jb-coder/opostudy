using OpoStudy.Domain.Questions;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class SourceUrlPolicyBoeTests
{
    [Fact]
    public void TryParseBoeSource_WithAnchor_ReturnsNormAndBlock()
    {
        var ok = SourceUrlPolicy.TryParseBoeSource("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9", out var normId, out var blockId);

        ok.ShouldBeTrue();
        normId.ShouldBe("BOE-A-2015-10565");
        blockId.ShouldBe("a9");
    }

    [Fact]
    public void TryParseBoeSource_WithoutAnchor_ReturnsNullBlock()
    {
        var ok = SourceUrlPolicy.TryParseBoeSource("https://www.boe.es/buscar/act.php?id=BOE-A-1978-31229", out var normId, out var blockId);

        ok.ShouldBeTrue();
        normId.ShouldBe("BOE-A-1978-31229");
        blockId.ShouldBeNull();
    }

    [Fact]
    public void IsBoeNormId_WithTrailingNewline_ReturnsFalse()
    {
        SourceUrlPolicy.IsBoeNormId("BOE-A-2015-10565").ShouldBeTrue();
        SourceUrlPolicy.IsBoeNormId("BOE-A-2015-10565\n").ShouldBeFalse();
    }

    [Theory]
    [InlineData("https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679")]
    [InlineData("https://www.boe.es/buscar/doc.php?id=BOE-A-2015-10565")]
    [InlineData("https://www.boe.es/buscar/act.php?id=BOE-B-2015-10565")]
    [InlineData("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565x")]
    [InlineData("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565%0A")]
    [InlineData("https://www.boe.es/buscar/act.php")]
    [InlineData("not a url")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParseBoeSource_WithOtherUrl_ReturnsFalse(string? url)
    {
        SourceUrlPolicy.TryParseBoeSource(url, out var normId, out var blockId).ShouldBeFalse();

        normId.ShouldBeEmpty();
        blockId.ShouldBeNull();
    }
}