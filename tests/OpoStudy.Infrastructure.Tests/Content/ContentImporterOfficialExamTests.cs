using Microsoft.EntityFrameworkCore;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Import of the official exams and of their questions (spec 0060).</summary>
public sealed class ContentImporterOfficialExamTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string UniqueSlug() => "t" + Guid.NewGuid().ToString("N")[..12];

    private static string OfficialKey(string officialSlug, int number) => $"official/{officialSlug}/{number:D3}";

    private static OfficialExamQuestionContent OfficialQuestion(
        string officialSlug,
        int number,
        int part,
        bool reserve = false,
        bool annulled = false,
        string? caseCode = null,
        string? note = null,
        string statement = "¿Pregunta oficial?") =>
        new(
            number,
            part,
            reserve,
            annulled,
            caseCode,
            note,
            new QuestionContent(OfficialKey(officialSlug, number), statement, "Porque sí.", "Plantilla definitiva", [new("A", true), new("B", false), new("C", false)]));

    /// <summary>Part 1: questions 1-3 and reserve 101. Part 2: questions 4-5 and reserve 102. Case A on question 4.</summary>
    private static OfficialExamContent Official(string officialSlug, Func<OfficialExamQuestionContent, bool>? keep = null, string title = "Examen oficial", int duration = 60) =>
        new(
            officialSlug,
            title,
            "Junta de Andalucía",
            "Acceso libre",
            new DateOnly(2025, 2, 22),
            duration,
            6m,
            [new OfficialExamSource("Cuestionario", "https://example.org/cuestionario.pdf")],
            [new OfficialExamPart(1, "Primera parte", 3, 6m, 2m, 3), new OfficialExamPart(2, "Segunda parte", 2, 4m, null, 3)],
            [new OfficialExamCase("A", "Supuesto A", "Texto común")],
            [.. new[]
            {
                OfficialQuestion(officialSlug, 1, 1),
                OfficialQuestion(officialSlug, 2, 1),
                OfficialQuestion(officialSlug, 3, 1),
                OfficialQuestion(officialSlug, 101, 1, reserve: true),
                OfficialQuestion(officialSlug, 4, 2, caseCode: "A"),
                OfficialQuestion(officialSlug, 5, 2),
                OfficialQuestion(officialSlug, 102, 2, reserve: true),
            }.Where(q => keep?.Invoke(q) ?? true)]);

    private static ExamContent Exam(string slug, params OfficialExamContent[] officialExams) =>
        new(slug, "Programador", "Diputación", "C1", [], [], null, officialExams);

    private async Task<ImportReport> ImportAsync(ExamContent exam, bool dryRun = false)
    {
        await using var db = postgres.CreateContext();
        return await new ContentImporter(db).ImportAsync([exam], dryRun, Ct);
    }

    private async Task<OfficialExam> LoadAsync(string examSlug, string officialSlug)
    {
        await using var db = postgres.CreateContext();
        var exam = await db.Exams.SingleAsync(e => e.Slug == examSlug, Ct);
        return await db.OfficialExams.AsNoTracking().SingleAsync(o => o.ExamId == exam.Id && o.Slug == officialSlug, Ct);
    }

    [Fact]
    public async Task ImportAsync_NewOfficialExam_CreatesItWithItsQuestionsAndDetails()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();

        var report = await ImportAsync(Exam(slug, Official(officialSlug)));

        report.OfficialExams.ShouldBe(new ImportCounts(1, 0, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(7, 0, 0, 0));
        var official = await LoadAsync(slug, officialSlug);
        official.IsActive.ShouldBeTrue();
        official.Title.ShouldBe("Examen oficial");
        official.HeldOn.ShouldBe(new DateOnly(2025, 2, 22));
        official.PassScore.ShouldBe(6m);
        official.MaxScore.ShouldBe(10m);
        official.Sources.ShouldHaveSingleItem().Url.ShouldBe("https://example.org/cuestionario.pdf");
        official.Parts.Select(p => (p.Number, p.OrdinaryCount, p.PassScore, p.PenaltyDivisor)).ShouldBe([(1, 3, 2m, 3), (2, 2, null, 3)]);
        official.Cases.ShouldHaveSingleItem().Statement.ShouldBe("Texto común");
        official.OrderedQuestions.Select(q => q.Number).ShouldBe([1, 2, 3, 101, 4, 5, 102]);
        official.Questions.Single(q => q.Number == 4).CaseCode.ShouldBe("A");

        await using var db = postgres.CreateContext();
        var questions = await db.Questions.Where(q => q.OfficialExamId == official.Id).ToListAsync(Ct);
        questions.Count.ShouldBe(7);
        questions.ShouldAllBe(q => q.TopicId == null && q.PracticalCaseId == null && q.IsActive);
        questions.Select(q => q.Key).ShouldContain(OfficialKey(officialSlug, 4));
    }

    [Fact]
    public async Task ImportAsync_OfficialExamTwice_ChangesNothing()
    {
        var slug = UniqueSlug();
        var exam = Exam(slug, Official(UniqueSlug()));
        await ImportAsync(exam);

        var report = await ImportAsync(exam);

        report.OfficialExams.ShouldBe(new ImportCounts(0, 0, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(0, 0, 0, 0));
    }

    [Fact]
    public async Task ImportAsync_DryRun_SavesNothing()
    {
        var slug = UniqueSlug();

        var report = await ImportAsync(Exam(slug, Official(UniqueSlug())), dryRun: true);

        report.OfficialExams.ShouldBe(new ImportCounts(1, 0, 0, 0));
        await using var db = postgres.CreateContext();
        (await db.Exams.AnyAsync(e => e.Slug == slug, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task ImportAsync_ChangedDetailsAndQuestionText_UpdatesThem()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(officialSlug)));
        var changed = Official(officialSlug, title: "Otro título", duration: 90) with
        {
            Questions = [.. Official(officialSlug).Questions.Select(q => q.Number == 1 ? q with { Question = q.Question with { Statement = "¿Cambiada?" } } : q)],
        };

        var report = await ImportAsync(Exam(slug, changed));

        report.OfficialExams.ShouldBe(new ImportCounts(0, 1, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(0, 1, 0, 0));
        var official = await LoadAsync(slug, officialSlug);
        official.Title.ShouldBe("Otro título");
        official.DurationMinutes.ShouldBe(90);
        await using var db = postgres.CreateContext();
        (await db.Questions.SingleAsync(q => q.Key == OfficialKey(officialSlug, 1), Ct)).Statement.ShouldBe("¿Cambiada?");
    }

    [Fact]
    public async Task ImportAsync_AnnulledAndOutdatedNoteChange_UpdatesThePlacement()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(officialSlug)));
        var changed = Official(officialSlug) with
        {
            Questions = [.. Official(officialSlug).Questions.Select(q => q.Number == 2 ? q with { IsAnnulled = true, OutdatedNote = "La norma cambió." } : q)],
        };

        var report = await ImportAsync(Exam(slug, changed));

        report.OfficialExams.ShouldBe(new ImportCounts(0, 1, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(0, 0, 0, 0));
        var second = (await LoadAsync(slug, officialSlug)).Questions.Single(q => q.Number == 2);
        second.IsAnnulled.ShouldBeTrue();
        second.OutdatedNote.ShouldBe("La norma cambió.");
    }

    [Fact]
    public async Task ImportAsync_ReserveQuestionRemovedAndBack_DeactivatesAndReactivatesIt()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(officialSlug)));

        var removed = await ImportAsync(Exam(slug, Official(officialSlug, keep: q => q.Number != 102)));
        await using (var db = postgres.CreateContext())
        {
            (await db.Questions.SingleAsync(q => q.Key == OfficialKey(officialSlug, 102), Ct)).IsActive.ShouldBeFalse();
        }

        var back = await ImportAsync(Exam(slug, Official(officialSlug)));

        removed.Questions.ShouldBe(new ImportCounts(0, 0, 1, 0));
        back.Questions.ShouldBe(new ImportCounts(0, 0, 0, 1));
        (await LoadAsync(slug, officialSlug)).Questions.Count.ShouldBe(7);
        await using var verify = postgres.CreateContext();
        (await verify.Questions.SingleAsync(q => q.Key == OfficialKey(officialSlug, 102), Ct)).IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task ImportAsync_ReserveQuestionAddedToAnExistingExam_PlacesIt()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(officialSlug, keep: q => q.Number != 102)));

        var report = await ImportAsync(Exam(slug, Official(officialSlug)));

        report.OfficialExams.ShouldBe(new ImportCounts(0, 1, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(1, 0, 0, 0));
        (await LoadAsync(slug, officialSlug)).Questions.Select(q => q.Number).Order().ShouldBe([1, 2, 3, 4, 5, 101, 102]);
    }

    [Fact]
    public async Task ImportAsync_OfficialExamRemovedAndBack_DeactivatesAndReactivatesItAndItsQuestions()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(officialSlug)));

        var removed = await ImportAsync(Exam(slug));
        var official = await LoadAsync(slug, officialSlug);
        await using (var db = postgres.CreateContext())
        {
            official.IsActive.ShouldBeFalse();
            (await db.Questions.CountAsync(q => q.OfficialExamId == official.Id && q.IsActive, Ct)).ShouldBe(0);
        }

        var back = await ImportAsync(Exam(slug, Official(officialSlug)));

        removed.OfficialExams.ShouldBe(new ImportCounts(0, 0, 1, 0));
        removed.Questions.ShouldBe(new ImportCounts(0, 0, 7, 0));
        back.OfficialExams.ShouldBe(new ImportCounts(0, 0, 0, 1));
        back.Questions.ShouldBe(new ImportCounts(0, 0, 0, 7));
        (await LoadAsync(slug, officialSlug)).IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task ImportAsync_QuestionKeyOfATopicQuestion_FailsWithOwnerKindChanged()
    {
        var slug = UniqueSlug();
        var officialSlug = UniqueSlug();
        var topicQuestion = new QuestionContent(OfficialKey(officialSlug, 1), "¿Pregunta de tema?", "Porque sí.", "CE, art. 1", [new("A", true), new("B", false)]);
        await ImportAsync(new ExamContent(slug, "Programador", "Diputación", "C1", [new TopicContent("uno", 1, "Tema uno", "Bloque I", [topicQuestion])], []));

        var exception = await Should.ThrowAsync<ContentImportException>(() => ImportAsync(Exam(slug, Official(officialSlug))));

        exception.Message.ShouldContain("question.owner_kind_changed");
    }

    [Fact]
    public async Task ImportAsync_AnotherOfficialSlug_CreatesItAndDeactivatesTheMissingOne()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, Official(UniqueSlug())));
        var report = await ImportAsync(Exam(slug, Official(UniqueSlug())));

        // A second official exam with other keys is just created; the first one is deactivated with its questions.
        report.OfficialExams.ShouldBe(new ImportCounts(1, 0, 1, 0));
        report.Questions.ShouldBe(new ImportCounts(7, 0, 7, 0));
    }
}