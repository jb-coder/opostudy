using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Quizzes;

/// <summary>
/// When a user has to review a question again. It stores the FSRS memory state (stability and difficulty); the next
/// day is the one where the probability of remembering drops to the user's desired retention.
/// </summary>
public sealed class ReviewSchedule
{
    private ReviewSchedule()
    {
    }

    public Guid UserId { get; private set; }
    public Guid QuestionId { get; private set; }

    /// <summary>Days after which the probability of remembering drops to 90 %.</summary>
    public double Stability { get; private set; }

    /// <summary>How hard the question is for the user, from 1 to 10.</summary>
    public double Difficulty { get; private set; }

    /// <summary>Day (in the user's time zone) of the answer that last changed the schedule.</summary>
    public DateOnly LastReviewedOn { get; private set; }

    /// <summary>First day (in the user's time zone) the question is due for review.</summary>
    public DateOnly DueOn { get; private set; }

    /// <summary>Time (UTC) of the answer that last changed the schedule or was the latest seen.</summary>
    public DateTimeOffset LastAnsweredAt { get; private set; }

    /// <summary>First answer of the question.</summary>
    public static ReviewSchedule Start(
        Guid userId,
        Guid questionId,
        ReviewRating rating,
        DateOnly day,
        DateTimeOffset answeredAt,
        double desiredRetention)
    {
        CheckIds(userId, questionId);
        CheckRetention(desiredRetention);

        var stability = Fsrs.InitialStability(rating);
        return new ReviewSchedule
        {
            UserId = userId,
            QuestionId = questionId,
            Stability = stability,
            Difficulty = Fsrs.InitialDifficulty(rating),
            LastReviewedOn = day,
            DueOn = day.AddDays(Fsrs.NextInterval(stability, desiredRetention)),
            LastAnsweredAt = answeredAt.ToUniversalTime(),
        };
    }

    /// <summary>
    /// Applies an answer given on <paramref name="day"/>. An answer older than the last one changes nothing.
    /// Returns whether anything changed.
    /// </summary>
    public bool Register(ReviewRating rating, DateOnly day, DateTimeOffset answeredAt, double desiredRetention)
    {
        CheckRetention(desiredRetention);

        answeredAt = answeredAt.ToUniversalTime();
        if (answeredAt < LastAnsweredAt)
        {
            return false;
        }

        // A negative number (the user changed time zone) counts as the same day.
        var elapsedDays = Math.Max(0, day.DayNumber - LastReviewedOn.DayNumber);
        var retrievability = Fsrs.Retrievability(elapsedDays, Stability);
        var nextStability = Fsrs.NextStability(Difficulty, Stability, retrievability, rating, elapsedDays);
        var nextDifficulty = Fsrs.NextDifficulty(Difficulty, rating);

        Stability = nextStability;
        Difficulty = nextDifficulty;
        LastReviewedOn = day;
        DueOn = day.AddDays(Fsrs.NextInterval(nextStability, desiredRetention));
        LastAnsweredAt = answeredAt;
        return true;
    }

    public bool IsDueOn(DateOnly today) => DueOn <= today;

    private static void CheckIds(Guid userId, Guid questionId)
    {
        if (userId == Guid.Empty || questionId == Guid.Empty)
        {
            throw new DomainRuleException("review_schedule.invalid_id", "La programación de repaso necesita usuario y pregunta.");
        }
    }

    private static void CheckRetention(double desiredRetention)
    {
        if (!(desiredRetention is > 0 and < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(desiredRetention), desiredRetention, "The desired retention must be between 0 and 1.");
        }
    }
}
