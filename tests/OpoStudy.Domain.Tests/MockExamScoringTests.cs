using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class MockExamScoringTests
{
    [Fact]
    public void Calculate_WithSpecExample_ReturnsRoundedScore()
    {
        var score = MockExamScoring.Calculate(40, 10, 55, 20m, 0.5m);

        score.ShouldBe(12.73m);
    }

    [Fact]
    public void Calculate_WithNegativeNetCorrect_ReturnsZero()
    {
        var score = MockExamScoring.Calculate(10, 30, 55, 20m, 0.5m);

        score.ShouldBe(0m);
    }

    [Fact]
    public void Calculate_WithAllBlank_ReturnsZero()
    {
        MockExamScoring.Calculate(0, 0, 55, 20m, 0.5m).ShouldBe(0m);
    }

    [Fact]
    public void Calculate_WithAllCorrect_ReturnsMaxScore()
    {
        MockExamScoring.Calculate(55, 0, 55, 20m, 0.5m).ShouldBe(20m);
    }

    [Fact]
    public void Calculate_WithMidpoint_RoundsAwayFromZero()
    {
        // 1 * 1 / 8 = 0.125 -> 0.13
        MockExamScoring.Calculate(1, 0, 8, 1m, 0.5m).ShouldBe(0.13m);
    }

    [Fact]
    public void Calculate_WithoutPenalty_WrongAnswersDoNotSubtract()
    {
        MockExamScoring.Calculate(5, 5, 10, 10m, 0m).ShouldBe(5m);
    }

    [Fact]
    public void RiskEffect_WithLuckyGuesses_IsPositive()
    {
        // 6 correct (2 unsure), 4 incorrect (1 unsure), 10 questions, max 10, p = 0.5: 4.00 vs. 4 - 0.5*3 = 2.5.
        MockExamScoring.RiskEffect(6, 4, 2, 1, 10, 10m, 0.5m).ShouldBe(1.5m);
    }

    [Fact]
    public void RiskEffect_WithBadGuesses_IsNegative()
    {
        // 5 correct (0 unsure), 5 incorrect (4 unsure): 5 - 2.5 = 2.5 vs. 5 - 0.5 = 4.5.
        MockExamScoring.RiskEffect(5, 5, 0, 4, 10, 10m, 0.5m).ShouldBe(-2m);
    }

    [Fact]
    public void RiskEffect_WithoutUnsureAnswers_IsZero() =>
        MockExamScoring.RiskEffect(6, 4, 0, 0, 10, 10m, 0.5m).ShouldBe(0m);

    [Fact]
    public void RiskEffect_WhenScoreIsFlooredAtZero_RespectsTheMinimum()
    {
        // Real: 1 - 0.5*9 < 0 -> 0. Without the 8 unsure wrong: 1 - 0.5 = 0.5 -> 0.5.
        MockExamScoring.RiskEffect(1, 9, 0, 8, 10, 10m, 0.5m).ShouldBe(-0.5m);
    }
}
