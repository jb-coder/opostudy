namespace OpoStudy.Domain.StudyPlans;

/// <summary>Pure study-plan rules: countdown, suggested daily goal, coverage and readiness.</summary>
public static class StudyPlan
{
    /// <summary>Readiness percentage below which a started topic is <see cref="Readiness.Low"/>.</summary>
    public const int LowReadinessThreshold = 40;

    /// <summary>Readiness percentage from which a topic is <see cref="Readiness.High"/>.</summary>
    public const int HighReadinessThreshold = 70;

    /// <summary>Days until the exam: 0 is today, negative means it already took place.</summary>
    public static int DaysLeft(DateOnly examDate, DateOnly today) => examDate.DayNumber - today.DayNumber;

    /// <summary>
    /// Questions per day to see every pending question before the exam. Study days run from today to the day before
    /// the exam, so they equal <paramref name="daysLeft"/>. <c>null</c> when the exam is today or already passed.
    /// </summary>
    public static int? SuggestedDailyGoal(int pendingQuestions, int daysLeft)
    {
        if (daysLeft <= 0)
        {
            return null;
        }

        if (pendingQuestions <= 0)
        {
            return 0;
        }

        return (int)(((long)pendingQuestions + daysLeft - 1) / daysLeft);
    }

    public static int CoveragePercent(int seen, int available)
    {
        if (available <= 0)
        {
            return 0;
        }

        return Clamp(Math.Round(100d * seen / available, MidpointRounding.AwayFromZero));
    }

    public static int ReadinessPercent(int seen, int available, int correct, int answered)
    {
        if (available <= 0 || answered <= 0)
        {
            return 0;
        }

        var value = 100d * ((double)seen / available) * ((double)correct / answered);
        return Clamp(Math.Round(value, MidpointRounding.AwayFromZero));
    }

    public static Readiness ReadinessFor(int seen, int readinessPercent) =>
        seen <= 0 ? Readiness.NotStarted
        : readinessPercent < LowReadinessThreshold ? Readiness.Low
        : readinessPercent < HighReadinessThreshold ? Readiness.Medium
        : Readiness.High;

    private static int Clamp(double value) => (int)Math.Clamp(value, 0, 100);
}
