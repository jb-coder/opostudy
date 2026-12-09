using OpoStudy.Domain.StudyPlans;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class StudyPlanTests
{
    private static readonly DateOnly Today = new(2026, 3, 10);

    [Theory]
    [InlineData(30, 30)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    [InlineData(-5, -5)]
    public void DaysLeft_ExamDateRelativeToToday_ReturnsDifference(int offset, int expected) =>
        StudyPlan.DaysLeft(Today.AddDays(offset), Today).ShouldBe(expected);

    [Theory]
    [InlineData(100, 10, 10)]
    [InlineData(101, 10, 11)]
    [InlineData(1, 30, 1)]
    [InlineData(50, 1, 50)]
    public void SuggestedDailyGoal_PendingAndDays_RoundsUp(int pending, int daysLeft, int expected) =>
        StudyPlan.SuggestedDailyGoal(pending, daysLeft).ShouldBe(expected);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void SuggestedDailyGoal_NothingPending_ReturnsZero(int pending) =>
        StudyPlan.SuggestedDailyGoal(pending, 10).ShouldBe(0);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SuggestedDailyGoal_ExamTodayOrPassed_ReturnsNull(int daysLeft)
    {
        StudyPlan.SuggestedDailyGoal(50, daysLeft).ShouldBeNull();
        StudyPlan.SuggestedDailyGoal(0, daysLeft).ShouldBeNull();
    }

    [Fact]
    public void SuggestedDailyGoal_HugePending_DoesNotOverflow() =>
        StudyPlan.SuggestedDailyGoal(int.MaxValue, 2).ShouldBe(1073741824);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 0)]
    [InlineData(0, 10, 0)]
    [InlineData(1, 8, 13)]
    [InlineData(1, 3, 33)]
    [InlineData(2, 3, 67)]
    [InlineData(10, 10, 100)]
    [InlineData(12, 10, 100)]
    public void CoveragePercent_SeenAndAvailable_ReturnsRoundedAndCapped(int seen, int available, int expected) =>
        StudyPlan.CoveragePercent(seen, available).ShouldBe(expected);

    [Theory]
    [InlineData(5, 0, 3, 4, 0)]
    [InlineData(5, 10, 0, 0, 0)]
    [InlineData(10, 10, 10, 10, 100)]
    [InlineData(5, 10, 3, 4, 38)]
    [InlineData(5, 10, 5, 5, 50)]
    [InlineData(20, 10, 9, 9, 100)]
    [InlineData(10, 10, 12, 10, 100)]
    public void ReadinessPercent_SeenAvailableCorrectAnswered_ReturnsRoundedAndCapped(int seen, int available, int correct, int answered, int expected) =>
        StudyPlan.ReadinessPercent(seen, available, correct, answered).ShouldBe(expected);

    [Theory]
    [InlineData(0, 0, Readiness.NotStarted)]
    [InlineData(0, 90, Readiness.NotStarted)]
    [InlineData(1, 0, Readiness.Low)]
    [InlineData(1, 39, Readiness.Low)]
    [InlineData(1, 40, Readiness.Medium)]
    [InlineData(1, 69, Readiness.Medium)]
    [InlineData(1, 70, Readiness.High)]
    [InlineData(1, 100, Readiness.High)]
    public void ReadinessFor_SeenAndPercent_ReturnsLevel(int seen, int percent, Readiness expected) =>
        StudyPlan.ReadinessFor(seen, percent).ShouldBe(expected);
}
