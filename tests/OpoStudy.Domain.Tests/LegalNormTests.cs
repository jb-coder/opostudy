using OpoStudy.Domain.LegalNorms;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class LegalNormTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Updated = new(2026, 11, 19, 9, 4, 52, TimeSpan.Zero);

    private static LegalNorm Baseline()
    {
        var norm = LegalNorm.Create("BOE-A-2015-10565");
        norm.ApplyIndex(Updated, [("a1", new DateOnly(2015, 10, 2)), ("a2", new DateOnly(2020, 1, 1))], Now);
        return norm;
    }

    [Fact]
    public void ApplyIndex_FirstTime_ReturnsNoChanges()
    {
        var norm = LegalNorm.Create("BOE-A-2015-10565");

        var changes = norm.ApplyIndex(Updated, [("a1", new DateOnly(2015, 10, 2)), ("a2", new DateOnly(2020, 1, 1))], Now);

        changes.ShouldBeEmpty();
        norm.Blocks.Count.ShouldBe(2);
        norm.UpdatedAt.ShouldBe(Updated);
        norm.CheckedAt.ShouldBe(Now);
    }

    [Fact]
    public void ApplyIndex_NewerBlockDate_ReturnsChange()
    {
        var norm = Baseline();

        var changes = norm.ApplyIndex(Updated.AddDays(5), [("a1", new DateOnly(2015, 10, 2)), ("a2", new DateOnly(2026, 12, 1))], Now.AddDays(1));

        changes.ShouldBe([new LegalNormBlockChange("a2", new DateOnly(2026, 12, 1))]);
        norm.Blocks.Single(b => b.BlockId == "a2").UpdatedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void ApplyIndex_NewBlock_ReturnsNoChange()
    {
        var norm = Baseline();

        var changes = norm.ApplyIndex(Updated.AddDays(5), [("a1", new DateOnly(2015, 10, 2)), ("a3", new DateOnly(2026, 12, 1))], Now);

        changes.ShouldBeEmpty();
        norm.Blocks.Count.ShouldBe(3);
    }

    [Fact]
    public void ApplyIndex_OlderOrEqualBlockDate_ReturnsNoChange()
    {
        var norm = Baseline();

        var changes = norm.ApplyIndex(Updated.AddDays(5), [("a1", new DateOnly(2015, 10, 2)), ("a2", new DateOnly(2019, 1, 1))], Now);

        changes.ShouldBeEmpty();
        norm.Blocks.Single(b => b.BlockId == "a2").UpdatedOn.ShouldBe(new DateOnly(2020, 1, 1));
    }

    [Fact]
    public void MarkChecked_Always_UpdatesDates()
    {
        var norm = Baseline();

        norm.MarkChecked(Updated, Now.AddDays(1));

        norm.CheckedAt.ShouldBe(Now.AddDays(1));
    }
}
