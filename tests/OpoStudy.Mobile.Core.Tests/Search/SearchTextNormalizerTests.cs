using OpoStudy.Mobile.Core.Search;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Search;

public sealed class SearchTextNormalizerTests
{
    [Theory]
    [InlineData("Análisis", "analisis")]
    [InlineData("SILENCIO Administrativo", "silencio administrativo")]
    [InlineData("Año", "ano")]
    [InlineData("Ñandú", "nandu")]
    [InlineData("RAID 5", "raid 5")]
    public void Normalize_AccentsCaseAndEnye_AreRemoved(string text, string expected) =>
        SearchTextNormalizer.Normalize(text).ShouldBe(expected);

    [Fact]
    public void Words_SeparatorsThatAreNotLettersOrDigits_SplitTheText()
    {
        var words = SearchTextNormalizer.Words("Art. 21.1 (LPAC), «silencio»; sí/no - ok");

        words.ShouldBe(["art", "21", "1", "lpac", "silencio", "si", "no", "ok"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ...  ")]
    public void Words_NullBlankOrOnlySeparators_ReturnsNoWords(string? text) =>
        SearchTextNormalizer.Words(text).ShouldBeEmpty();
}
