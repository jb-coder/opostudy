using OpoStudy.Domain.Common;
using OpoStudy.Domain.StudyPlans;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class ExamDateTests
{
    private static readonly DateOnly Today = new(2026, 3, 10);
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.FromHours(1));

    [Theory]
    [InlineData(0)]
    [InlineData(1095)]
    public void Create_TodayOrLimit_Succeeds(int offset)
    {
        var examDate = ExamDate.Create(Guid.NewGuid(), Guid.NewGuid(), Today.AddDays(offset), Today, Now);

        examDate.Date.ShouldBe(Today.AddDays(offset));
        examDate.UpdatedAt.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1096)]
    public void Create_OutOfRange_ThrowsInvalid(int offset) =>
        Should.Throw<DomainRuleException>(() => ExamDate.Create(Guid.NewGuid(), Guid.NewGuid(), Today.AddDays(offset), Today, Now))
            .Code.ShouldBe("exam_date.invalid");

    [Theory]
    [InlineData(0)]
    [InlineData(1095)]
    public void Reschedule_TodayOrLimit_ChangesDate(int offset)
    {
        var examDate = ExamDate.Create(Guid.NewGuid(), Guid.NewGuid(), Today.AddDays(10), Today, Now);
        var later = Now.AddHours(2);

        examDate.Reschedule(Today.AddDays(offset), Today, later);

        examDate.Date.ShouldBe(Today.AddDays(offset));
        examDate.UpdatedAt.ShouldBe(later);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1096)]
    public void Reschedule_OutOfRange_ThrowsAndKeepsDate(int offset)
    {
        var examDate = ExamDate.Create(Guid.NewGuid(), Guid.NewGuid(), Today.AddDays(10), Today, Now);

        Should.Throw<DomainRuleException>(() => examDate.Reschedule(Today.AddDays(offset), Today, Now))
            .Code.ShouldBe("exam_date.invalid");
        examDate.Date.ShouldBe(Today.AddDays(10));
    }
}
