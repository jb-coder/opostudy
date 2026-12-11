using OpoStudy.Domain.Gradings;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class GradingTimingTests
{
    private static readonly int Cap = (int)GradingTiming.MaxTimeSpent.TotalSeconds;

    [Fact]
    public void Normalize_WithNull_ReturnsNull() => GradingTiming.Normalize(null).ShouldBeNull();

    [Fact]
    public void Normalize_WithZero_ReturnsZero() => GradingTiming.Normalize(0).ShouldBe(0);

    [Fact]
    public void Normalize_WithTypicalTime_ReturnsIt() => GradingTiming.Normalize(4320).ShouldBe(4320);

    [Fact]
    public void Normalize_WithExactlyTheCap_ReturnsIt() => GradingTiming.Normalize(Cap).ShouldBe(Cap);

    [Fact]
    public void Normalize_WithCapPlusOne_ReturnsNull() => GradingTiming.Normalize(Cap + 1).ShouldBeNull();

    [Fact]
    public void Normalize_WithNegative_Throws() =>
        Should.Throw<ArgumentOutOfRangeException>(() => GradingTiming.Normalize(-1));

    [Fact]
    public void MaxTimeSpent_IsTwentyFourHours() => GradingTiming.MaxTimeSpent.ShouldBe(TimeSpan.FromHours(24));
}
