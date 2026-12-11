using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;

using OpoStudy.Domain.Exams;
using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Reading and importing review sheets (spec 0075).</summary>
public sealed class ContentReviewSheetsTests(PostgresFixture postgres)
{
    private const string Exam = "exam-a";
    private const string Boe = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string UniqueSlug() => "t" + Guid.NewGuid().ToString("N")[..12];

    private static JsonObject SheetNode(string slug = "lpac-plazos", string topic = "uno") =>
        new()
        {
            ["slug"] = slug,
            ["topic"] = topic,
            ["title"] = "Plazos",
            ["sources"] = new JsonArray(Boe),
            ["sourceVerifiedOn"] = "2026-12-11",
            ["sections"] = new JsonArray(
                new JsonObject
                {
                    ["title"] = "Iniciación",
                    ["columns"] = new JsonArray("Trámite", "Plazo", "Cómputo"),
                    ["rows"] = new JsonArray(
                        Row("Subsanar", "10 días", "Hábiles"),
                        Row("Resolver", "3 meses", "Naturales")),
                    ["note"] = "Una nota.",
                },
                new JsonObject
                {
                    ["title"] = "Instrucción",
                    ["columns"] = new JsonArray("Trámite", "Plazo"),
                    ["rows"] = new JsonArray(Row("Alegaciones", "10 días")),
                }),
        };

    private static JsonObject Row(params string[] cells) =>
        new() { ["cells"] = new JsonArray([.. cells.Select(c => (JsonNode)JsonValue.Create(c)!)]), ["reference"] = "Art. 1 LPAC" };

    private static ContentReadResult Read(JsonObject sheet, string fileName = "lpac-plazos", params (string Name, JsonObject Node)[] others)
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1), ("dos", 2));
        content.Write($"exams/{Exam}/review-sheets/{fileName}.json", sheet.ToJsonString());
        foreach (var (name, node) in others)
        {
            content.Write($"exams/{Exam}/review-sheets/{name}.json", node.ToJsonString());
        }

        return ContentReader.Read(content.Root);
    }

    private static ContentError SingleError(JsonObject sheet, string fileName = "lpac-plazos") =>
        Read(sheet, fileName).Errors.ShouldHaveSingleItem();

    [Fact]
    public void Read_ValidSheet_ReturnsIt()
    {
        var result = Read(SheetNode());

        result.Errors.ShouldBeEmpty();
        var sheet = result.Exams.Single().ReviewSheetItems.ShouldHaveSingleItem();
        sheet.Slug.ShouldBe("lpac-plazos");
        sheet.TopicSlug.ShouldBe("uno");
        sheet.Sources.ShouldBe([Boe]);
        sheet.SourceVerifiedOn.ShouldBe(new DateOnly(2026, 12, 11));
        sheet.Sections.Count.ShouldBe(2);
        sheet.Sections[0].Rows[1].Cells.ShouldBe(["Resolver", "3 meses", "Naturales"]);
        sheet.Sections[0].Note.ShouldBe("Una nota.");
        sheet.Sections[1].Note.ShouldBeNull();
    }

    [Fact]
    public void Read_ExamWithoutReviewSheets_HasNone()
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldBeEmpty();
        result.Exams.Single().ReviewSheetItems.ShouldBeEmpty();
    }

    [Fact]
    public void Read_RowWithMissingCell_ReportsJsonPathAndFile()
    {
        var sheet = SheetNode();
        sheet["sections"]![0]!["rows"]![1]!["cells"]!.AsArray().RemoveAt(2);

        var error = SingleError(sheet);

        error.File.ShouldBe($"exams/{Exam}/review-sheets/lpac-plazos.json");
        error.Path.ShouldBe("$.sections[0].rows[1].cells");
        error.Message.ShouldContain("review_sheet.invalid_cells");
    }

    [Fact]
    public void Read_UnknownTopic_ReportsError() =>
        SingleError(SheetNode(topic: "inexistente")).Path.ShouldBe("$.topic");

    [Fact]
    public void Read_SlugDifferentFromFileName_ReportsError() =>
        SingleError(SheetNode(slug: "otro-slug")).Path.ShouldBe("$.slug");

    [Fact]
    public void Read_RepeatedSlug_ReportsError()
    {
        var result = Read(SheetNode(slug: "dup-slug"), fileName: "dup-slug", ("DUP-SLUG-copy", SheetNode(slug: "dup-slug")));

        result.Errors.ShouldContain(e => e.Path == "$.slug" && e.File.EndsWith("DUP-SLUG-copy.json", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_SourceNotFromBoe_ReportsError()
    {
        var sheet = SheetNode();
        sheet["sources"] = new JsonArray("https://example.org/ley");

        var error = SingleError(sheet);

        error.Path.ShouldBe("$.sources");
        error.Message.ShouldContain("review_sheet.invalid_sources");
    }

    [Fact]
    public void Read_FutureVerificationDate_ReportsError()
    {
        var sheet = SheetNode();
        sheet["sourceVerifiedOn"] = DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        SingleError(sheet).Path.ShouldBe("$.sourceVerifiedOn");
    }

    [Fact]
    public void Read_CellWithSurroundingSpace_ReportsError()
    {
        var sheet = SheetNode();
        sheet["sections"]![1]!["rows"]![0]!["cells"]![1] = " 10 días";

        SingleError(sheet).Path.ShouldBe("$.sections[1].rows[0].cells");
    }

    [Fact]
    public void Read_DuplicateColumns_ReportsSectionColumnsPath()
    {
        var sheet = SheetNode();
        sheet["sections"]![1]!["columns"] = new JsonArray("Trámite", "Trámite");

        SingleError(sheet).Path.ShouldBe("$.sections[1].columns");
    }

    [Fact]
    public void Read_SectionTitleAndNoteTooLong_ReportEachPath()
    {
        var sheet = SheetNode();
        sheet["sections"]![0]!["title"] = new string('t', 121);
        sheet["sections"]![0]!["note"] = new string('n', 501);

        var errors = Read(sheet).Errors;

        errors.Select(e => e.Path).ShouldBe(["$.sections[0].title"], "the note is checked once the title is valid");
    }

    [Fact]
    public void Read_NoRows_ReportsRowsPath()
    {
        var sheet = SheetNode();
        sheet["sections"]![1]!["rows"] = new JsonArray();

        SingleError(sheet).Path.ShouldBe("$.sections[1].rows");
    }

    [Fact]
    public void Read_UnknownProperty_ReportsError()
    {
        var sheet = SheetNode();
        sheet["extra"] = 1;

        SingleError(sheet).Message.ShouldContain("extra");
    }

    [Fact]
    public void Read_ReviewSheetsFolder_IsAcceptedByTheStructureCheck()
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));
        content.Write($"exams/{Exam}/review-sheets/lpac-plazos.json", SheetNode().ToJsonString());
        content.Write($"exams/{Exam}/other-folder/x.json", "{}");

        var errors = ContentReader.Read(content.Root).Errors;

        errors.ShouldHaveSingleItem().File.ShouldBe($"exams/{Exam}/other-folder/x.json");
    }

    [Fact]
    public void Read_SheetsAreReadEvenWhenExamJsonIsBroken()
    {
        using var content = new TempContent();
        content.Write($"exams/{Exam}/exam.json", "{ broken");
        content.Write($"exams/{Exam}/review-sheets/lpac-plazos.json", SheetNode(topic: "x").ToJsonString().Replace("2026-12-11", "oops", StringComparison.Ordinal));

        var errors = ContentReader.Read(content.Root).Errors;

        errors.ShouldContain(e => e.File.EndsWith("exam.json", StringComparison.Ordinal));
        errors.ShouldContain(e => e.File.EndsWith("lpac-plazos.json", StringComparison.Ordinal));
    }

    // Importer

    private static ReviewSheetContent Sheet(string slug, string title = "Plazos", string cell = "10 días", string topic = "uno") =>
        new(
            slug,
            topic,
            title,
            [Boe],
            new DateOnly(2026, 12, 11),
            [new ReviewSheetSection("Iniciación", ["Trámite", "Plazo"], [new ReviewSheetRow(["Subsanar", cell], "Art. 68.1 LPAC")], "Nota")]);

    private static ExamContent Content(string slug, params ReviewSheetContent[] sheets) =>
        new(
            slug,
            "Programador",
            "Diputación",
            "C1",
            [new TopicContent("uno", 1, "Tema uno", null, []), new TopicContent("dos", 2, "Tema dos", null, [])],
            [],
            null,
            null,
            sheets);

    private async Task<ImportReport> ImportAsync(ExamContent exam)
    {
        await using var db = postgres.CreateContext();
        return await new ContentImporter(db).ImportAsync([exam], dryRun: false, Ct);
    }

    [Fact]
    public async Task ImportAsync_NewSheet_CreatesItWithItsSections()
    {
        var slug = UniqueSlug();

        var report = await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        report.ReviewSheets.ShouldBe(new ImportCounts(1, 0, 0, 0));
        await using var db = postgres.CreateContext();
        var sheet = await db.ReviewSheets.SingleAsync(s => db.Exams.Any(e => e.Id == s.ExamId && e.Slug == slug), Ct);
        sheet.Slug.ShouldBe("lpac-plazos");
        sheet.Sources.ShouldBe([Boe]);
        sheet.SourceVerifiedOn.ShouldBe(new DateOnly(2026, 12, 11));
        var section = sheet.Sections.ShouldHaveSingleItem();
        section.Columns.ShouldBe(["Trámite", "Plazo"]);
        section.Rows.ShouldHaveSingleItem().Cells.ShouldBe(["Subsanar", "10 días"]);
        section.Note.ShouldBe("Nota");
        (await db.Topics.SingleAsync(t => t.Id == sheet.TopicId, Ct)).Slug.ShouldBe("uno");
    }

    [Fact]
    public async Task ImportAsync_SameContentAgain_ChangesNothing()
    {
        var slug = UniqueSlug();
        await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        var again = await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        again.ReviewSheets.ShouldBe(new ImportCounts(0, 0, 0, 0));
    }

    [Fact]
    public async Task ImportAsync_ChangedCell_UpdatesTheSheet()
    {
        var slug = UniqueSlug();
        await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        var report = await ImportAsync(Content(slug, Sheet("lpac-plazos", cell: "15 días")));

        report.ReviewSheets.ShouldBe(new ImportCounts(0, 1, 0, 0));
        await using var db = postgres.CreateContext();
        var sheet = await db.ReviewSheets.SingleAsync(s => db.Exams.Any(e => e.Id == s.ExamId && e.Slug == slug), Ct);
        sheet.Sections[0].Rows[0].Cells[1].ShouldBe("15 días");
    }

    [Fact]
    public async Task ImportAsync_MovedToAnotherTopic_UpdatesTheSheet()
    {
        var slug = UniqueSlug();
        await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        var report = await ImportAsync(Content(slug, Sheet("lpac-plazos", topic: "dos")));

        report.ReviewSheets.ShouldBe(new ImportCounts(0, 1, 0, 0));
        await using var db = postgres.CreateContext();
        var sheet = await db.ReviewSheets.SingleAsync(s => db.Exams.Any(e => e.Id == s.ExamId && e.Slug == slug), Ct);
        (await db.Topics.SingleAsync(t => t.Id == sheet.TopicId, Ct)).Slug.ShouldBe("dos");
    }

    [Fact]
    public async Task ImportAsync_SheetRemovedFromContent_DeletesIt()
    {
        var slug = UniqueSlug();
        await ImportAsync(Content(slug, Sheet("lpac-plazos"), Sheet("lpac-otra")));

        var report = await ImportAsync(Content(slug, Sheet("lpac-plazos")));

        report.ReviewSheets.ShouldBe(new ImportCounts(0, 0, 1, 0));
        await using var db = postgres.CreateContext();
        var slugs = await db.ReviewSheets.Where(s => db.Exams.Any(e => e.Id == s.ExamId && e.Slug == slug)).Select(s => s.Slug).ToListAsync(Ct);
        slugs.ShouldBe(["lpac-plazos"]);
    }

    [Fact]
    public async Task ImportAsync_DryRun_SavesNoSheet()
    {
        var slug = UniqueSlug();
        await using (var db = postgres.CreateContext())
        {
            var report = await new ContentImporter(db).ImportAsync([Content(slug, Sheet("lpac-plazos"))], dryRun: true, Ct);
            report.ReviewSheets.ShouldBe(new ImportCounts(1, 0, 0, 0));
        }

        await using var check = postgres.CreateContext();
        (await check.ReviewSheets.AnyAsync(s => check.Exams.Any(e => e.Id == s.ExamId && e.Slug == slug), Ct)).ShouldBeFalse();
    }
}
