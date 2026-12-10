using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class GuessingStrategyTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("0.25", "0.2")]
    [InlineData("0.33", "0.2481203007518796992481203008")]
    [InlineData("1", "0.5")]
    public void BreakEven_WithPenalty_ReturnsPOverOnePlusP(string penalty, string expected)
    {
        var result = GuessingStrategy.BreakEven(decimal.Parse(penalty, System.Globalization.CultureInfo.InvariantCulture));

        result.ShouldBe(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void BreakEven_WithOneThird_IsAQuarter() =>
        GuessingStrategy.BreakEven(1m / 3m).ShouldBe(0.25m, 0.0000001m);

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    public void BreakEven_OutOfRange_Throws(double penalty) =>
        Should.Throw<ArgumentOutOfRangeException>(() => GuessingStrategy.BreakEven((decimal)penalty));

    [Fact]
    public void Advise_WithoutPenaltyRatio_ReturnsNotEnoughData() =>
        GuessingStrategy.Advise(50, 40, null).ShouldBe(GuessingAdvice.NotEnoughData);

    [Fact]
    public void Advise_WithZeroPenalty_ReturnsNoPenalty() =>
        GuessingStrategy.Advise(0, 0, 0m).ShouldBe(GuessingAdvice.NoPenalty);

    [Fact]
    public void Advise_With19Unsure_ReturnsNotEnoughData() =>
        GuessingStrategy.Advise(19, 19, 0.25m).ShouldBe(GuessingAdvice.NotEnoughData);

    [Fact]
    public void Advise_With20Unsure_Decides() =>
        GuessingStrategy.Advise(20, 20, 0.25m).ShouldBe(GuessingAdvice.Answer);

    [Fact]
    public void Advise_AboveBreakEven_ReturnsAnswer() =>
        GuessingStrategy.Advise(40, 11, 0.25m).ShouldBe(GuessingAdvice.Answer);

    [Fact]
    public void Advise_BelowBreakEven_ReturnsLeaveBlank() =>
        GuessingStrategy.Advise(40, 7, 0.25m).ShouldBe(GuessingAdvice.LeaveBlank);

    [Fact]
    public void Advise_ExactlyAtBreakEven_ReturnsLeaveBlank() =>
        GuessingStrategy.Advise(50, 10, 0.25m).ShouldBe(GuessingAdvice.LeaveBlank);

    [Fact]
    public void NetPerTen_WithMostlyCorrect_IsPositive() =>
        GuessingStrategy.NetPerTen(20, 14, 0.25m).ShouldBe(6.3m);

    [Fact]
    public void NetPerTen_WithMostlyWrong_IsNegative() =>
        GuessingStrategy.NetPerTen(20, 2, 0.5m).ShouldBe(-3.5m);

    [Fact]
    public void NetPerTen_WithNoAnswers_IsZero() =>
        GuessingStrategy.NetPerTen(0, 0, 0.25m).ShouldBe(0m);
}
