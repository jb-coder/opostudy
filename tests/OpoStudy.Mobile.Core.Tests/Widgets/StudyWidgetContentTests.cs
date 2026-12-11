using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Widgets;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Widgets;

public sealed class StudyWidgetContentTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private static ReminderSnapshot Progress(DateOnly date, int answered = 3, int goal = 10, bool met = false, int streak = 12) =>
        new(date, answered, goal, met, streak);

    [Fact]
    public void For_NoProgress_ShowsSignedOut()
    {
        var content = StudyWidgetContent.For(null, new DueReviewsSnapshot(Today, 4, Guid.NewGuid()), Today);

        content.SignedIn.ShouldBeFalse();
        content.Description.ShouldBe("OpoStudy. Toca para abrir la app.");
        StudyWidgetContent.SignedOutText.ShouldBe("Abre OpoStudy para empezar");
    }

    [Fact]
    public void For_TodayGoalPending_ShowsAnsweredOverGoal()
    {
        var content = StudyWidgetContent.For(Progress(Today), null, Today);

        content.SignedIn.ShouldBeTrue();
        content.Streak.ShouldBe("12 días");
        content.Goal.ShouldBe("3/10");
        content.GoalMet.ShouldBeFalse();
    }

    [Fact]
    public void For_TodayGoalMet_ShowsDone()
    {
        var content = StudyWidgetContent.For(Progress(Today, answered: 10, met: true), null, Today);

        content.Goal.ShouldBe("Hecho");
        content.GoalMet.ShouldBeTrue();
        content.Description.ShouldContain("Objetivo de hoy cumplido.");
    }

    [Fact]
    public void For_StreakOfOne_UsesSingularLabel()
    {
        var content = StudyWidgetContent.For(Progress(Today, streak: 1), null, Today);

        content.Streak.ShouldBe("1 día");
        content.Description.ShouldStartWith("Racha de 1 día.");
    }

    [Fact]
    public void For_YesterdayGoalMet_KeepsStreakAndResetsGoal()
    {
        var content = StudyWidgetContent.For(Progress(Today.AddDays(-1), answered: 10, met: true, streak: 5), null, Today);

        content.Streak.ShouldBe("5 días");
        content.Goal.ShouldBe("0/10");
        content.GoalMet.ShouldBeFalse();
    }

    [Fact]
    public void For_YesterdayGoalNotMet_ResetsStreak()
    {
        var content = StudyWidgetContent.For(Progress(Today.AddDays(-1), met: false, streak: 5), null, Today);

        content.Streak.ShouldBe("0 días");
        content.Goal.ShouldBe("0/10");
    }

    [Fact]
    public void For_YesterdayGoalMetWithoutStreak_ShowsZero()
    {
        var content = StudyWidgetContent.For(Progress(Today.AddDays(-1), met: true, streak: 0), null, Today);

        content.Streak.ShouldBe("0 días");
    }

    [Fact]
    public void For_OldSnapshot_ResetsStreakAndGoal()
    {
        var content = StudyWidgetContent.For(Progress(Today.AddDays(-3), answered: 10, met: true, streak: 9), null, Today);

        content.Streak.ShouldBe("0 días");
        content.Goal.ShouldBe("0/10");
        content.GoalMet.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, "0", "repasos")]
    [InlineData(1, "1", "repaso")]
    [InlineData(7, "7", "repasos")]
    public void For_DueReviewsOfToday_ShowsCount(int count, string expected, string label)
    {
        var content = StudyWidgetContent.For(Progress(Today), new DueReviewsSnapshot(Today, count, Guid.NewGuid()), Today);

        content.Reviews.ShouldBe(expected);
        content.ReviewsLabel.ShouldBe(label);
    }

    [Fact]
    public void For_DueReviewsOfAnotherDay_ShowsDash()
    {
        var content = StudyWidgetContent.For(Progress(Today), new DueReviewsSnapshot(Today.AddDays(-1), 7, Guid.NewGuid()), Today);

        content.Reviews.ShouldBe("—");
        content.Description.ShouldNotContain("repaso");
    }

    [Fact]
    public void For_NoDueReviews_ShowsDash()
    {
        StudyWidgetContent.For(Progress(Today), null, Today).Reviews.ShouldBe("—");
    }

    [Fact]
    public void For_FullData_DescribesEverything()
    {
        var content = StudyWidgetContent.For(Progress(Today), new DueReviewsSnapshot(Today, 7, Guid.NewGuid()), Today);

        content.Description.ShouldBe("Racha de 12 días. Objetivo de hoy: 3 de 10 preguntas. 7 repasos pendientes. Toca para estudiar hoy.");
    }
}
