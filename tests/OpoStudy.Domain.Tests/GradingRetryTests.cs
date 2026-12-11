using OpoStudy.Domain.Gradings;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Users;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class GradingRetryTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private static PracticalCase NewCase(int criterionBPoints = 3, int parts = 2)
    {
        var data = new List<PracticalCasePartData>
        {
            new("Part 0", "Model 0", [new GradingCriterionData("Criterion A", 2), new GradingCriterionData("Criterion B", criterionBPoints)]),
            new("Part 1", "Model 1", [new GradingCriterionData("Criterion C", 4)]),
        };
        return PracticalCase.Create(Guid.CreateVersion7(), "test/practical-cases/0001", "Title", null, "Statement", 30, data.Take(parts).ToList());
    }

    private static Grading Completed(PracticalCase practicalCase, decimal[] part0, decimal[] part1, Guid? previousId = null)
    {
        var answers = practicalCase.Parts.Select((_, i) => $"answer {i}").ToList();
        var grading = Grading.Submit(UserId, practicalCase, answers, Now, previousGradingId: previousId);
        grading.Start(Now);
        var outcome = new GradingOutcome(
            [.. new[] { new PartOutcome(part0, "Feedback 0"), new PartOutcome(part1, "Feedback 1") }.Take(practicalCase.Parts.Count)],
            "General feedback",
            "test",
            10,
            20);
        grading.Complete(outcome, Now);
        return grading;
    }

    [Fact]
    public void Submit_WithPreviousGradingId_StoresIt()
    {
        var previousId = Guid.CreateVersion7();

        var grading = Grading.Submit(UserId, NewCase(), ["a", "b"], Now, previousGradingId: previousId);

        grading.PreviousGradingId.ShouldBe(previousId);
    }

    [Fact]
    public void Submit_WithoutPreviousGradingId_LeavesItNull() =>
        Grading.Submit(UserId, NewCase(), ["a", "b"], Now).PreviousGradingId.ShouldBeNull();

    [Theory]
    [InlineData("a", "a", true)]
    [InlineData("  a\r\nb  ", "a\nb", true)]
    [InlineData("a b", "a  b", false)]
    [InlineData("A", "a", false)]
    [InlineData("", "  ", true)]
    public void AreSame_SinglePart_NormalizesWhitespaceAndLineEndings(string left, string right, bool expected) =>
        GradingAnswers.AreSame([left], [right]).ShouldBe(expected);

    [Fact]
    public void AreSame_DifferentPartCount_IsFalse() =>
        GradingAnswers.AreSame(["a"], ["a", string.Empty]).ShouldBeFalse();

    [Fact]
    public void AreSame_OnePartDiffers_IsFalse() =>
        GradingAnswers.AreSame(["a", "b"], ["a", "c"]).ShouldBeFalse();

    [Theory]
    [InlineData(15.0, 25, null, 25, 60)]
    [InlineData(18.0, 25, 15.0, 25, 12)]
    [InlineData(15.0, 25, 18.0, 25, 0)]
    [InlineData(15.0, 25, 15.0, 25, 0)]
    [InlineData(10.0, 10, 10.0, 20, 50)]
    public void ForPracticalCaseImprovement_ReturnsOnlyTheXpAboveTheBestPrevious(
        double score, int maxPoints, double? previous, int previousMax, int expected) =>
        XpRules.ForPracticalCaseImprovement((decimal)score, maxPoints, (decimal?)previous, previousMax).ShouldBe(expected);

    [Fact]
    public void Compare_SameRubric_PairsPartsAndCriteria()
    {
        var previous = Completed(NewCase(), [1m, 2m], [3m]);
        var current = Completed(NewCase(), [2m, 3m], [4m]);

        var result = GradingComparison.Compare(previous, current);

        result.Select(p => p.Order).ShouldBe([0, 1]);
        result[0].PreviousScore.ShouldBe(3m);
        result[0].PreviousAwarded.ShouldBe([1m, 2m]);
        result[1].PreviousScore.ShouldBe(3m);
        result[1].PreviousAwarded.ShouldBe([3m]);
    }

    [Fact]
    public void Compare_CriterionPointsChanged_LeavesThatCriterionWithoutComparison()
    {
        var previous = Completed(NewCase(criterionBPoints: 3), [1m, 2m], [3m]);
        var current = Completed(NewCase(criterionBPoints: 4), [2m, 3m], [4m]);

        var result = GradingComparison.Compare(previous, current);

        result[0].PreviousAwarded.ShouldBe([1m, null]);

        // The part maximum changed too (5 vs 6): no difference of the part either.
        result[0].PreviousScore.ShouldBeNull();
        result[1].PreviousScore.ShouldBe(3m);
    }

    [Fact]
    public void Compare_PartAddedInTheCurrentRubric_HasNoPrevious()
    {
        var previous = Completed(NewCase(parts: 1), [1m, 2m], [3m]);
        var current = Completed(NewCase(parts: 2), [2m, 3m], [4m]);

        var result = GradingComparison.Compare(previous, current);

        result[0].PreviousScore.ShouldBe(3m);
        result[1].PreviousScore.ShouldBeNull();
        result[1].PreviousAwarded.ShouldBe([null]);
    }

    [Fact]
    public void Compare_CurrentNotCompleted_IsEmpty()
    {
        var previous = Completed(NewCase(), [1m, 2m], [3m]);
        var pending = Grading.Submit(UserId, NewCase(), ["a", "b"], Now);

        GradingComparison.Compare(previous, pending).ShouldBeEmpty();
    }
}
