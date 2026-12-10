using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class SourceChangeTextsTests
{
    [Fact]
    public void Notice_WithDate_FormatsDayMonthYear() =>
        SourceChangeTexts.Notice(new DateOnly(2026, 1, 5)).ShouldBe("Esta norma se modificó el 05/01/2026 y la pregunta está en revisión.");

    [Fact]
    public void NoticeOrNull_WithoutDate_ReturnsNull() =>
        SourceChangeTexts.NoticeOrNull(null).ShouldBeNull();

    [Fact]
    public void SummaryItem_WithNotice_ShowsIt()
    {
        var item = new SummaryItem(1, "Statement", true, "Explanation", "CE art. 1", SourceChangeNotice: SourceChangeTexts.Notice(new DateOnly(2026, 12, 1)));

        item.HasSourceChangeNotice.ShouldBeTrue();
    }

    [Fact]
    public void SummaryItem_WithoutNotice_HidesIt() =>
        new SummaryItem(1, "Statement", true, "Explanation", "CE art. 1").HasSourceChangeNotice.ShouldBeFalse();
}
