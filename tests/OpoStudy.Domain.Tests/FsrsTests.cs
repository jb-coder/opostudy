using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

/// <summary>
/// Expected values come from py-fsrs 6.3.4: Scheduler(learning_steps=(), relearning_steps=(), enable_fuzzing=False,
/// maximum_interval=365, desired_retention=...), with reviews at midnight UTC.
/// </summary>
public sealed class FsrsTests
{
    private const double Tolerance = 1e-4;

    [Theory]
    [InlineData(ReviewRating.Again, 0.212, 6.4133, 1)]
    [InlineData(ReviewRating.Hard, 1.2931, 5.112171, 1)]
    [InlineData(ReviewRating.Good, 2.3065, 2.118104, 2)]
    [InlineData(ReviewRating.Easy, 8.2956, 1.0, 8)]
    public void Initial_Rating_MatchesReference(ReviewRating rating, double stability, double difficulty, int interval)
    {
        Fsrs.InitialStability(rating).ShouldBe(stability, Tolerance);
        Fsrs.InitialDifficulty(rating).ShouldBe(difficulty, Tolerance);
        Fsrs.NextInterval(stability, 0.9).ShouldBe(interval);
    }

    [Fact]
    public void Retrievability_ElapsedEqualsStability_IsNinetyPercent() =>
        Fsrs.Retrievability(10, 10).ShouldBe(0.9, 1e-9);

    [Fact]
    public void Retrievability_NoTimeElapsed_IsOne() =>
        Fsrs.Retrievability(0, 5).ShouldBe(1.0, 1e-9);

    [Theory]
    [InlineData(10.0, 0.9, 10)]
    [InlineData(2.3065, 0.9, 2)]
    [InlineData(2.3065, 0.8, 8)]
    [InlineData(2.3065, 0.95, 1)]
    [InlineData(0.212, 0.9, 1)]
    [InlineData(100000.0, 0.9, 365)]
    public void NextInterval_StabilityAndRetention_IsRoundedAndBounded(double stability, double retention, int expected) =>
        Fsrs.NextInterval(stability, retention).ShouldBe(expected);

    [Fact]
    public void NextInterval_HigherRetention_IsNotLonger()
    {
        Fsrs.NextInterval(30, 0.95).ShouldBeLessThan(Fsrs.NextInterval(30, 0.8));
    }

    [Fact]
    public void NextDifficulty_Bounds_AreRespected()
    {
        var d = 9.9;
        for (var i = 0; i < 20; i++)
        {
            d = Fsrs.NextDifficulty(d, ReviewRating.Again);
        }

        d.ShouldBeLessThanOrEqualTo(Fsrs.MaxDifficulty);

        for (var i = 0; i < 200; i++)
        {
            d = Fsrs.NextDifficulty(d, ReviewRating.Easy);
        }

        d.ShouldBeGreaterThanOrEqualTo(Fsrs.MinDifficulty);
    }

    // Reference sequences: (days since the previous review, rating, stability, difficulty, interval).
    [Fact]
    public void Sequence_GoodOnEveryDueDate_MatchesReference() =>
        AssertSequence(
            0.9,
            (0, ReviewRating.Good, 2.306500, 2.118104, 2),
            (2, ReviewRating.Good, 10.964332, 2.111214, 11),
            (11, ReviewRating.Good, 46.280217, 2.104331, 46),
            (46, ReviewRating.Good, 162.862202, 2.097455, 163),
            (163, ReviewRating.Good, 497.447194, 2.090586, 365));

    [Fact]
    public void Sequence_AgainAfterSeveralGood_MatchesReference() =>
        AssertSequence(
            0.9,
            (0, ReviewRating.Good, 2.306500, 2.118104, 2),
            (2, ReviewRating.Good, 10.964332, 2.111214, 11),
            (11, ReviewRating.Good, 46.280217, 2.104331, 46),
            (46, ReviewRating.Again, 2.932580, 7.389976, 3),
            (3, ReviewRating.Good, 7.778226, 7.377814, 8));

    [Fact]
    public void Sequence_Hard_MatchesReference() =>
        AssertSequence(
            0.9,
            (0, ReviewRating.Good, 2.306500, 2.118104, 2),
            (2, ReviewRating.Hard, 7.513320, 4.752858, 8),
            (8, ReviewRating.Good, 26.407944, 4.743334, 26),
            (26, ReviewRating.Hard, 57.093761, 6.495609, 57));

    [Fact]
    public void Sequence_EarlyReviews_MatchesReference() =>
        AssertSequence(
            0.9,
            (0, ReviewRating.Good, 2.306500, 2.118104, 2),
            (1, ReviewRating.Good, 7.315301, 2.111214, 7),
            (2, ReviewRating.Good, 16.127272, 2.104331, 16),
            (1, ReviewRating.Good, 20.375198, 2.097455, 20));

    [Fact]
    public void Sequence_SameDayReviews_UseShortTermStability() =>
        AssertSequence(
            0.9,
            (0, ReviewRating.Good, 2.306500, 2.118104, 2),
            (0, ReviewRating.Good, 2.306500, 2.111214, 2),
            (0, ReviewRating.Again, 0.775084, 7.392238, 1),
            (0, ReviewRating.Hard, 0.775084, 8.254075, 1),
            (2, ReviewRating.Good, 2.956306, 8.241049, 3));

    [Fact]
    public void Sequence_Retention80_MatchesReference() =>
        AssertSequence(
            0.8,
            (0, ReviewRating.Good, 2.306500, 2.118104, 8),
            (8, ReviewRating.Good, 22.768180, 2.111214, 75),
            (75, ReviewRating.Good, 157.239067, 2.104331, 365),
            (365, ReviewRating.Good, 714.745608, 2.097455, 365),
            (365, ReviewRating.Good, 1399.702031, 2.090586, 365));

    [Fact]
    public void Sequence_Retention95_MatchesReference() =>
        AssertSequence(
            0.95,
            (0, ReviewRating.Good, 2.306500, 2.118104, 1),
            (1, ReviewRating.Good, 7.315301, 2.111214, 3),
            (3, ReviewRating.Good, 19.833473, 2.104331, 8),
            (8, ReviewRating.Good, 48.199593, 2.097455, 19),
            (19, ReviewRating.Good, 106.554855, 2.090586, 43));

    private static void AssertSequence(double retention, params (int ElapsedDays, ReviewRating Rating, double Stability, double Difficulty, int Interval)[] steps)
    {
        double stability = 0;
        double difficulty = 0;
        for (var i = 0; i < steps.Length; i++)
        {
            var step = steps[i];
            if (i == 0)
            {
                stability = Fsrs.InitialStability(step.Rating);
                difficulty = Fsrs.InitialDifficulty(step.Rating);
            }
            else
            {
                var r = Fsrs.Retrievability(step.ElapsedDays, stability);
                var nextStability = Fsrs.NextStability(difficulty, stability, r, step.Rating, step.ElapsedDays);
                difficulty = Fsrs.NextDifficulty(difficulty, step.Rating);
                stability = nextStability;
            }

            stability.ShouldBe(step.Stability, Tolerance, $"stability at step {i}");
            difficulty.ShouldBe(step.Difficulty, Tolerance, $"difficulty at step {i}");
            Fsrs.NextInterval(stability, retention).ShouldBe(step.Interval, $"interval at step {i}");
        }
    }
}
