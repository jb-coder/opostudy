namespace OpoStudy.Domain.Quizzes;

/// <summary>What to do with the questions the user is unsure about.</summary>
public enum GuessingAdvice
{
    NoPenalty,
    NotEnoughData,
    Answer,
    LeaveBlank,
}

/// <summary>Pure rules to decide whether answering unsure questions pays off given the exam penalty.</summary>
public static class GuessingStrategy
{
    public const int MinUnsureAnswers = 20;

    /// <summary>Probability of being right above which answering pays off: p / (1 + p).</summary>
    public static decimal BreakEven(decimal penaltyRatio)
    {
        ValidatePenalty(penaltyRatio);
        return penaltyRatio / (1 + penaltyRatio);
    }

    public static GuessingAdvice Advise(int unsureAnswered, int unsureCorrect, decimal? penaltyRatio)
    {
        if (penaltyRatio is null)
        {
            return GuessingAdvice.NotEnoughData;
        }

        var p = penaltyRatio.Value;
        ValidatePenalty(p);
        if (p == 0)
        {
            return GuessingAdvice.NoPenalty;
        }

        if (unsureAnswered < MinUnsureAnswers)
        {
            return GuessingAdvice.NotEnoughData;
        }

        return unsureCorrect * (1 + p) > unsureAnswered * p ? GuessingAdvice.Answer : GuessingAdvice.LeaveBlank;
    }

    /// <summary>Net correct answers gained (or lost) for every ten unsure questions answered.</summary>
    public static decimal NetPerTen(int unsureAnswered, int unsureCorrect, decimal penaltyRatio)
    {
        if (unsureAnswered <= 0)
        {
            return 0;
        }

        var net = 10 * (unsureCorrect - ((unsureAnswered - unsureCorrect) * penaltyRatio)) / unsureAnswered;
        return Math.Round(net, 1, MidpointRounding.AwayFromZero);
    }

    private static void ValidatePenalty(decimal penaltyRatio)
    {
        if (penaltyRatio is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(penaltyRatio), penaltyRatio, "The penalty ratio must be between 0 and 1.");
        }
    }
}
