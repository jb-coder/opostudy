using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class AnswerTimingTests
{
    [Fact]
    public void Normalize_Null_ReturnsNull() => AnswerTiming.Normalize(null).ShouldBeNull();

    [Fact]
    public void Normalize_Zero_ReturnsZero() => AnswerTiming.Normalize(0).ShouldBe(0);

    [Fact]
    public void Normalize_ExactCap_IsKept() => AnswerTiming.Normalize(300_000).ShouldBe(300_000);

    [Fact]
    public void Normalize_AboveCap_ReturnsNull() => AnswerTiming.Normalize(300_001).ShouldBeNull();

    [Fact]
    public void Normalize_Negative_Throws() =>
        Should.Throw<ArgumentOutOfRangeException>(() => AnswerTiming.Normalize(-1));

    [Theory]
    [InlineData(100, 100, 60.0)]
    [InlineData(80, 100, 48.0)]
    [InlineData(10, 3, 200.0)]
    [InlineData(1, 7, 8.6)] // 60 / 7 = 8.571...
    public void ExamSecondsPerQuestion_RoundsToOneDecimal(int minutes, int questions, double expected) =>
        AnswerTiming.ExamSecondsPerQuestion(TimeSpan.FromMinutes(minutes), questions).ShouldBe((decimal)expected);

    [Fact]
    public void ExamSecondsPerQuestion_RoundsHalfAwayFromZero() =>
        AnswerTiming.ExamSecondsPerQuestion(TimeSpan.FromSeconds(1.25), 1).ShouldBe(1.3m);

    [Fact]
    public void ExamSecondsPerQuestion_ZeroQuestions_Throws() =>
        Should.Throw<ArgumentOutOfRangeException>(() => AnswerTiming.ExamSecondsPerQuestion(TimeSpan.FromMinutes(10), 0));

    [Theory]
    [InlineData(48.0, 100, 80.0)]
    [InlineData(34.5, 100, 57.5)]
    [InlineData(1.0, 7, 0.1)] // 7 / 60 = 0.1166...
    public void ProjectedMinutes_RoundsToOneDecimal(double seconds, int questions, double expected) =>
        AnswerTiming.ProjectedMinutes((decimal)seconds, questions).ShouldBe((decimal)expected);
}
