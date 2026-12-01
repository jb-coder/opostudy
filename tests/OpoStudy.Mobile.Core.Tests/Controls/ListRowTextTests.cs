using OpoStudy.Mobile.Core.Controls;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Controls;

public sealed class ListRowTextTests
{
    [Fact]
    public void Description_TitleAndDetail_JoinsWithPeriod() =>
        ListRowText.Description("Test por tema", "8 preguntas para hoy").ShouldBe("Test por tema. 8 preguntas para hoy");

    [Theory]
    [InlineData("Simulacro", null)]
    [InlineData("Simulacro", "")]
    [InlineData("Simulacro", "  ")]
    public void Description_WithoutDetail_ReturnsTitle(string title, string? detail) =>
        ListRowText.Description(title, detail).ShouldBe("Simulacro");

    [Fact]
    public void Description_WithoutTitle_ReturnsDetail() =>
        ListRowText.Description(null, "Detalle").ShouldBe("Detalle");

    [Fact]
    public void Description_Empty_ReturnsEmpty() =>
        ListRowText.Description(null, null).ShouldBe(string.Empty);
}
