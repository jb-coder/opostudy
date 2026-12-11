using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class ReviewSheetTests
{
    private const string Boe = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565";

    private static readonly Guid ExamId = Guid.CreateVersion7();
    private static readonly Guid TopicId = Guid.CreateVersion7();
    private static readonly DateOnly Verified = new(2026, 12, 11);

    private static ReviewSheetRow Row(int cells = 2, string reference = "Art. 21.3 LPAC", string cell = "x") =>
        new([.. Enumerable.Repeat(cell, cells)], reference);

    private static ReviewSheetSection Section(
        string title = "Iniciación",
        IReadOnlyList<string>? columns = null,
        IReadOnlyList<ReviewSheetRow>? rows = null,
        string? note = null) =>
        new(title, columns ?? ["Trámite", "Plazo"], rows ?? [Row()], note);

    private static ReviewSheet Create(
        string slug = "lpac-plazos",
        string title = "Plazos",
        IReadOnlyList<string>? sources = null,
        IReadOnlyList<ReviewSheetSection>? sections = null) =>
        ReviewSheet.Create(ExamId, TopicId, slug, title, sources ?? [Boe], Verified, sections ?? [Section()]);

    private static void ShouldFail(Action action, string code) =>
        Should.Throw<DomainRuleException>(action).Code.ShouldBe(code);

    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        var sheet = Create(sections: [Section(note: "Una nota")]);

        sheet.Id.ShouldNotBe(Guid.Empty);
        sheet.ExamId.ShouldBe(ExamId);
        sheet.TopicId.ShouldBe(TopicId);
        sheet.Slug.ShouldBe("lpac-plazos");
        sheet.Title.ShouldBe("Plazos");
        sheet.Sources.ShouldBe([Boe]);
        sheet.SourceVerifiedOn.ShouldBe(Verified);
        sheet.Sections.ShouldHaveSingleItem().Note.ShouldBe("Una nota");
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("a-b-c")]
    [InlineData("lpac-2015")]
    public void Create_ValidSlug_Succeeds(string slug) => Create(slug: slug).Slug.ShouldBe(slug);

    [Fact]
    public void Create_SlugOfMaximumLength_Succeeds() => Create(slug: new string('a', 80));

    [Theory]
    [InlineData("ab")]
    [InlineData("Abc")]
    [InlineData("a_b")]
    [InlineData("-abc")]
    [InlineData("abc-")]
    [InlineData("a--b")]
    [InlineData(" abc")]
    [InlineData("")]
    public void Create_InvalidSlug_Throws(string slug) => ShouldFail(() => Create(slug: slug), "review_sheet.invalid_slug");

    [Fact]
    public void Create_SlugTooLong_Throws() => ShouldFail(() => Create(slug: new string('a', 81)), "review_sheet.invalid_slug");

    [Fact]
    public void Create_TitleOfMaximumLength_Succeeds() => Create(title: new string('t', 120));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" Plazos")]
    [InlineData("Plazos ")]
    public void Create_InvalidTitle_Throws(string title) => ShouldFail(() => Create(title: title), "review_sheet.invalid_title");

    [Fact]
    public void Create_TitleTooLong_Throws() => ShouldFail(() => Create(title: new string('t', 121)), "review_sheet.invalid_title");

    [Fact]
    public void Create_FiveSources_Succeeds() =>
        Create(sources: [.. Enumerable.Range(1, 5).Select(i => $"https://www.boe.es/{i}")]).Sources.Count.ShouldBe(5);

    [Fact]
    public void Create_NoSources_Throws() => ShouldFail(() => Create(sources: []), "review_sheet.invalid_sources");

    [Fact]
    public void Create_SixSources_Throws() =>
        ShouldFail(() => Create(sources: [.. Enumerable.Range(1, 6).Select(i => $"https://www.boe.es/{i}")]), "review_sheet.invalid_sources");

    [Theory]
    [InlineData("http://www.boe.es/x")]
    [InlineData("https://boe.es/x")]
    [InlineData("https://www.boe.es.evil.com/x")]
    [InlineData("https://www.boe.es@evil.com/x")]
    [InlineData("https://eur-lex.europa.eu/x")]
    [InlineData("www.boe.es/x")]
    [InlineData("")]
    public void Create_SourceNotFromBoe_Throws(string source) => ShouldFail(() => Create(sources: [source]), "review_sheet.invalid_sources");

    [Fact]
    public void Create_RepeatedSource_Throws() => ShouldFail(() => Create(sources: [Boe, Boe]), "review_sheet.invalid_sources");

    [Fact]
    public void Create_TenSections_Succeeds() =>
        Create(sections: [.. Enumerable.Repeat(Section(), 10)]).Sections.Count.ShouldBe(10);

    [Fact]
    public void Create_NoSections_Throws() => ShouldFail(() => Create(sections: []), "review_sheet.invalid_sections");

    [Fact]
    public void Create_ElevenSections_Throws() => ShouldFail(() => Create(sections: [.. Enumerable.Repeat(Section(), 11)]), "review_sheet.invalid_sections");

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" Iniciación")]
    [InlineData("Iniciación ")]
    public void Create_InvalidSectionTitle_Throws(string title) =>
        ShouldFail(() => Create(sections: [Section(title: title)]), "review_sheet.invalid_section_title");

    [Fact]
    public void Create_SectionTitleTooLong_Throws() =>
        ShouldFail(() => Create(sections: [Section(title: new string('t', 121))]), "review_sheet.invalid_section_title");

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Create_ValidColumnCount_Succeeds(int count) =>
        Create(sections: [Section(columns: [.. Enumerable.Range(1, count).Select(i => $"C{i}")], rows: [Row(cells: count)])]);

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Create_InvalidColumnCount_Throws(int count) =>
        ShouldFail(
            () => Create(sections: [Section(columns: [.. Enumerable.Range(1, count).Select(i => $"C{i}")], rows: [Row(cells: count)])]),
            "review_sheet.invalid_columns");

    [Theory]
    [InlineData("A", "")]
    [InlineData("A", " ")]
    [InlineData("A", " B")]
    [InlineData("A", "A")]
    public void Create_InvalidColumns_Throws(string first, string second) =>
        ShouldFail(() => Create(sections: [Section(columns: [first, second])]), "review_sheet.invalid_columns");

    [Fact]
    public void Create_ColumnLengthLimit_IsForty()
    {
        Create(sections: [Section(columns: [new string('c', 40), "B"])]);
        ShouldFail(() => Create(sections: [Section(columns: [new string('c', 41), "B"])]), "review_sheet.invalid_columns");
    }

    [Fact]
    public void Create_FortyRows_Succeeds() =>
        Create(sections: [Section(rows: [.. Enumerable.Repeat(Row(), 40)])]).Sections[0].Rows.Count.ShouldBe(40);

    [Fact]
    public void Create_NoRows_Throws() => ShouldFail(() => Create(sections: [Section(rows: [])]), "review_sheet.invalid_rows");

    [Fact]
    public void Create_FortyOneRows_Throws() =>
        ShouldFail(() => Create(sections: [Section(rows: [.. Enumerable.Repeat(Row(), 41)])]), "review_sheet.invalid_rows");

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Create_RowWithWrongCellCount_Throws(int cells) =>
        ShouldFail(() => Create(sections: [Section(rows: [Row(cells: cells)])]), "review_sheet.invalid_cells");

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" x")]
    [InlineData("x ")]
    public void Create_InvalidCell_Throws(string cell) =>
        ShouldFail(() => Create(sections: [Section(rows: [Row(cell: cell)])]), "review_sheet.invalid_cells");

    [Fact]
    public void Create_CellLengthLimit_Is300()
    {
        Create(sections: [Section(rows: [Row(cell: new string('c', 300))])]);
        ShouldFail(() => Create(sections: [Section(rows: [Row(cell: new string('c', 301))])]), "review_sheet.invalid_cells");
    }

    [Fact]
    public void Create_ReferenceLengthLimit_Is120()
    {
        Create(sections: [Section(rows: [Row(reference: new string('r', 120))])]);
        ShouldFail(() => Create(sections: [Section(rows: [Row(reference: new string('r', 121))])]), "review_sheet.invalid_reference");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" Art. 1")]
    public void Create_InvalidReference_Throws(string reference) =>
        ShouldFail(() => Create(sections: [Section(rows: [Row(reference: reference)])]), "review_sheet.invalid_reference");

    [Fact]
    public void Create_NoteLengthLimit_Is500()
    {
        Create(sections: [Section(note: new string('n', 500))]);
        ShouldFail(() => Create(sections: [Section(note: new string('n', 501))]), "review_sheet.invalid_note");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" n")]
    [InlineData("n ")]
    public void Create_InvalidNote_Throws(string note) =>
        ShouldFail(() => Create(sections: [Section(note: note)]), "review_sheet.invalid_note");

    [Fact]
    public void Update_WithInvalidData_LeavesTheSheetUntouched()
    {
        var sheet = Create();

        ShouldFail(() => sheet.Update(Guid.CreateVersion7(), "Otro", [Boe], Verified, [Section(note: new string('n', 501))]), "review_sheet.invalid_note");

        sheet.Title.ShouldBe("Plazos");
        sheet.TopicId.ShouldBe(TopicId);
    }

    [Fact]
    public void HasSameDetailsAs_DetectsAChangedCell()
    {
        var sheet = Create();

        sheet.HasSameDetailsAs(TopicId, "Plazos", [Boe], Verified, [Section()]).ShouldBeTrue();
        sheet.HasSameDetailsAs(TopicId, "Plazos", [Boe], Verified, [Section(rows: [Row(cell: "y")])]).ShouldBeFalse();
        sheet.HasSameDetailsAs(TopicId, "Plazos", [Boe], Verified.AddDays(1), [Section()]).ShouldBeFalse();
    }
}
