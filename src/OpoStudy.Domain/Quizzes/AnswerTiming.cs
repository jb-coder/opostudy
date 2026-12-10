namespace OpoStudy.Domain.Quizzes;

/// <summary>Rules about the time the user takes to answer a question and the pace of the real exam.</summary>
public static class AnswerTiming
{
    /// <summary>A longer time is considered a pause and is not stored.</summary>
    public static readonly TimeSpan MaxTimeSpent = TimeSpan.FromMinutes(5);

    /// <summary>Minimum number of timed answers needed to give a verdict or a projection.</summary>
    public const int MinTimedAnswers = 20;

    /// <summary>Normalizes a time in milliseconds: <c>null</c> stays, above <see cref="MaxTimeSpent"/> becomes <c>null</c>, negative throws.</summary>
    public static int? Normalize(int? timeSpentMs)
    {
        if (timeSpentMs is null)
        {
            return null;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(timeSpentMs.Value);
        return timeSpentMs.Value > MaxTimeSpent.TotalMilliseconds ? null : timeSpentMs;
    }

    /// <summary>Seconds per question of the real exam, with 1 decimal.</summary>
    public static decimal ExamSecondsPerQuestion(TimeSpan duration, int questionCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionCount);
        return Math.Round((decimal)duration.TotalSeconds / questionCount, 1, MidpointRounding.AwayFromZero);
    }

    /// <summary>Minutes needed to answer <paramref name="questionCount"/> questions at <paramref name="averageSeconds"/> each, with 1 decimal.</summary>
    public static decimal ProjectedMinutes(decimal averageSeconds, int questionCount) =>
        Math.Round(averageSeconds * questionCount / 60m, 1, MidpointRounding.AwayFromZero);
}
