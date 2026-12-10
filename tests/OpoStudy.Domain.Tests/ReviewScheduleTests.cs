using OpoStudy.Domain.Common;
using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class ReviewScheduleTests
{
    private const double Retention = 0.9;

    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid QuestionId = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 3, 10);
    private static readonly DateTimeOffset At = new(2026, 3, 10, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_Good_SetsInitialStateDueInTwoDays()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        schedule.Stability.ShouldBe(2.3065, 1e-4);
        schedule.Difficulty.ShouldBe(2.1181, 1e-4);
        schedule.LastReviewedOn.ShouldBe(Day);
        schedule.DueOn.ShouldBe(Day.AddDays(2));
        schedule.LastAnsweredAt.ShouldBe(At);
    }

    [Fact]
    public void Start_Again_IsDueTomorrow()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Again, Day, At, Retention);

        schedule.Stability.ShouldBe(0.212, 1e-4);
        schedule.DueOn.ShouldBe(Day.AddDays(1));
    }

    [Fact]
    public void Start_EmptyIds_Throws()
    {
        Should.Throw<DomainRuleException>(() => ReviewSchedule.Start(Guid.Empty, QuestionId, ReviewRating.Good, Day, At, Retention))
            .Code.ShouldBe("review_schedule.invalid_id");
        Should.Throw<DomainRuleException>(() => ReviewSchedule.Start(UserId, Guid.Empty, ReviewRating.Good, Day, At, Retention))
            .Code.ShouldBe("review_schedule.invalid_id");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-0.5)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    public void Start_RetentionOutOfRange_Throws(double retention) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, retention));

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void Register_RetentionOutOfRange_Throws(double retention)
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        Should.Throw<ArgumentOutOfRangeException>(() => schedule.Register(ReviewRating.Good, Day.AddDays(2), At.AddDays(2), retention));
    }

    [Fact]
    public void Register_GoodOnDueDay_GrowsStabilityAndMovesDueDate()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);
        var answeredAt = At.AddDays(2);

        var changed = schedule.Register(ReviewRating.Good, Day.AddDays(2), answeredAt, Retention);

        changed.ShouldBeTrue();
        schedule.Stability.ShouldBe(10.964332, 1e-4);
        schedule.Difficulty.ShouldBe(2.111214, 1e-4);
        schedule.LastReviewedOn.ShouldBe(Day.AddDays(2));
        schedule.DueOn.ShouldBe(Day.AddDays(13));
        schedule.LastAnsweredAt.ShouldBe(answeredAt);
    }

    [Fact]
    public void Register_Again_ShortensStabilityAndIncreasesDifficulty()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);
        var stability = schedule.Stability;
        var difficulty = schedule.Difficulty;

        schedule.Register(ReviewRating.Again, Day.AddDays(2), At.AddDays(2), Retention);

        schedule.Stability.ShouldBeLessThan(stability);
        schedule.Difficulty.ShouldBeGreaterThan(difficulty);
        schedule.DueOn.ShouldBeLessThanOrEqualTo(Day.AddDays(2).AddDays(2));
    }

    [Fact]
    public void Register_AnswerOlderThanLast_ChangesNothing()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        var changed = schedule.Register(ReviewRating.Again, Day, At.AddMinutes(-1), Retention);

        changed.ShouldBeFalse();
        schedule.Stability.ShouldBe(2.3065, 1e-4);
        schedule.DueOn.ShouldBe(Day.AddDays(2));
        schedule.LastAnsweredAt.ShouldBe(At);
    }

    [Fact]
    public void Register_OffsetAnswer_IsComparedInUtc()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        // 12:00 at +05:00 is 07:00 UTC, older than 10:00 UTC.
        var changed = schedule.Register(ReviewRating.Good, Day, new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.FromHours(5)), Retention);

        changed.ShouldBeFalse();
    }

    [Fact]
    public void Register_NegativeElapsedDays_IsTreatedAsSameDay()
    {
        var sameDay = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);
        var earlier = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        sameDay.Register(ReviewRating.Good, Day, At.AddHours(1), Retention);
        earlier.Register(ReviewRating.Good, Day.AddDays(-1), At.AddHours(1), Retention);

        earlier.Stability.ShouldBe(sameDay.Stability, 1e-9);
        earlier.Difficulty.ShouldBe(sameDay.Difficulty, 1e-9);
        earlier.LastReviewedOn.ShouldBe(Day.AddDays(-1));
    }

    [Fact]
    public void IsDueOn_DueDay_IsTrueFromThatDayOn()
    {
        var schedule = ReviewSchedule.Start(UserId, QuestionId, ReviewRating.Good, Day, At, Retention);

        schedule.IsDueOn(Day.AddDays(1)).ShouldBeFalse();
        schedule.IsDueOn(Day.AddDays(2)).ShouldBeTrue();
        schedule.IsDueOn(Day.AddDays(3)).ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, null, ReviewRating.Again)]
    [InlineData(false, AnswerConfidence.Sure, ReviewRating.Again)]
    [InlineData(true, null, ReviewRating.Good)]
    [InlineData(true, AnswerConfidence.Sure, ReviewRating.Good)]
    [InlineData(true, AnswerConfidence.Unsure, ReviewRating.Hard)]
    [InlineData(false, AnswerConfidence.Unsure, ReviewRating.Again)]
    public void From_CorrectnessAndConfidence_MapsToRating(bool isCorrect, AnswerConfidence? confidence, ReviewRating expected) =>
        ReviewRatings.From(isCorrect, confidence).ShouldBe(expected);
}
