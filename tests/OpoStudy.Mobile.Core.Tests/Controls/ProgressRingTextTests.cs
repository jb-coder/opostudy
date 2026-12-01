using OpoStudy.Mobile.Core.Controls;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Controls;

public sealed class ProgressRingTextTests
{
    [Theory]
    [InlineData(-0.5, 0)]
    [InlineData(0, 0)]
    [InlineData(0.4, 0.4)]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(double.NaN, 0)]
    public void Clamp_Value_StaysBetweenZeroAndOne(double input, double expected) =>
        ProgressRingText.Clamp(input).ShouldBe(expected);

    [Theory]
    [InlineData(0, "0 %")]
    [InlineData(0.404, "40 %")]
    [InlineData(0.405, "41 %")]
    [InlineData(1, "100 %")]
    [InlineData(2, "100 %")]
    [InlineData(-1, "0 %")]
    public void Percentage_Value_ReturnsWholePercent(double input, string expected) =>
        ProgressRingText.Percentage(input).ShouldBe(expected);

    [Fact]
    public void Description_WithLabel_PrefixesLabel() =>
        ProgressRingText.Description(0.5, "Objetivo diario").ShouldBe("Objetivo diario: 50 %");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Description_WithoutLabel_ReturnsPercentageOnly(string? label) =>
        ProgressRingText.Description(0.5, label).ShouldBe("50 %");
}
