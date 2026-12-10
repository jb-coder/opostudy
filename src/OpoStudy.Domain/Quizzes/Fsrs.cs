namespace OpoStudy.Domain.Quizzes;

/// <summary>
/// FSRS-6 spaced repetition formulas (pure functions), following the reference implementation py-fsrs (MIT license,
/// https://github.com/open-spaced-repetition/py-fsrs) version 6.3.4, with its 21 default parameters, no learning steps,
/// no fuzz and a maximum interval of <see cref="MaxIntervalDays"/> days. Parameters are not optimized per user.
/// </summary>
public static class Fsrs
{
    public const int MaxIntervalDays = 365;
    public const double MinStability = 0.001;
    public const double MinDifficulty = 1.0;
    public const double MaxDifficulty = 10.0;

    /// <summary>Default FSRS-6 parameters w0..w20 of py-fsrs 6.3.4.</summary>
    private static readonly double[] Parameters =
    [
        0.212,
        1.2931,
        2.3065,
        8.2956,
        6.4133,
        0.8334,
        3.0194,
        0.001,
        1.8722,
        0.1666,
        0.796,
        1.4835,
        0.0614,
        0.2629,
        1.6483,
        0.6014,
        1.8729,
        0.5425,
        0.0912,
        0.0658,
        0.1542,
    ];

    private static readonly double Decay = -Parameters[20];
    private static readonly double Factor = Math.Pow(0.9, 1 / Decay) - 1;

    public static double InitialStability(ReviewRating rating) =>
        Math.Max(Parameters[(int)rating - 1], MinStability);

    public static double InitialDifficulty(ReviewRating rating) =>
        ClampDifficulty(UnclampedInitialDifficulty(rating));

    /// <summary>Probability of remembering after <paramref name="elapsedDays"/> days, given the <paramref name="stability"/>.</summary>
    public static double Retrievability(double elapsedDays, double stability) =>
        Math.Pow(1 + (Factor * elapsedDays / stability), Decay);

    /// <summary>Days until the retrievability drops to <paramref name="desiredRetention"/>, rounded to even and kept in [1, <see cref="MaxIntervalDays"/>].</summary>
    public static int NextInterval(double stability, double desiredRetention)
    {
        var interval = stability / Factor * (Math.Pow(desiredRetention, 1 / Decay) - 1);
        var days = Math.Round(interval, MidpointRounding.ToEven);
        return (int)Math.Min(Math.Max(days, 1), MaxIntervalDays);
    }

    public static double NextDifficulty(double difficulty, ReviewRating rating)
    {
        var rate = (int)rating;
        var delta = -Parameters[6] * (rate - 3);
        var damped = difficulty + ((10 - difficulty) * delta / 9);
        var reverted = (Parameters[7] * UnclampedInitialDifficulty(ReviewRating.Easy)) + ((1 - Parameters[7]) * damped);
        return ClampDifficulty(reverted);
    }

    /// <summary>
    /// Stability after a review. <paramref name="retrievability"/> is computed with the previous stability and
    /// <paramref name="difficulty"/> is the previous difficulty. Same-day reviews (<paramref name="elapsedDays"/> = 0) use the short-term formula.
    /// </summary>
    public static double NextStability(double difficulty, double stability, double retrievability, ReviewRating rating, int elapsedDays)
    {
        var rate = (int)rating;
        double next;
        if (elapsedDays == 0)
        {
            var increase = Math.Exp(Parameters[17] * (rate - 3 + Parameters[18])) * Math.Pow(stability, -Parameters[19]);
            if (rating != ReviewRating.Again)
            {
                increase = Math.Max(increase, 1.0);
            }

            next = stability * increase;
        }
        else if (rating == ReviewRating.Again)
        {
            var longTerm = Parameters[11]
                * Math.Pow(difficulty, -Parameters[12])
                * (Math.Pow(stability + 1, Parameters[13]) - 1)
                * Math.Exp((1 - retrievability) * Parameters[14]);
            var shortTerm = stability / Math.Exp(Parameters[17] * Parameters[18]);
            next = Math.Min(longTerm, shortTerm);
        }
        else
        {
            var hardPenalty = rating == ReviewRating.Hard ? Parameters[15] : 1;
            var easyBonus = rating == ReviewRating.Easy ? Parameters[16] : 1;
            next = stability * (1
                + (Math.Exp(Parameters[8])
                    * (11 - difficulty)
                    * Math.Pow(stability, -Parameters[9])
                    * (Math.Exp((1 - retrievability) * Parameters[10]) - 1)
                    * hardPenalty
                    * easyBonus));
        }

        return Math.Max(next, MinStability);
    }

    private static double UnclampedInitialDifficulty(ReviewRating rating) =>
        Parameters[4] - Math.Exp(Parameters[5] * ((int)rating - 1)) + 1;

    private static double ClampDifficulty(double difficulty) =>
        Math.Min(Math.Max(difficulty, MinDifficulty), MaxDifficulty);
}
