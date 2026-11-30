using Microsoft.EntityFrameworkCore;

using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Import of the practical cases of test format and of their questions (spec 0038).</summary>
public sealed class ContentImporterTestCaseTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string UniqueSlug() => "t" + Guid.NewGuid().ToString("N")[..12];

    private static string CaseKey(string slug, int number = 1) => $"{slug}/practical-cases/{number:0000}";

    private static QuestionContent CaseQuestion(string slug, int caseNumber, int number, string statement = "¿Pregunta del supuesto?") =>
        new($"{CaseKey(slug, caseNumber)}/{number:00}", statement, "Porque sí.", "PostgreSQL 17, 7.2", [new("A", true), new("B", false), new("C", false)]);

    private static PracticalCaseContent TestCase(string slug, int number, int questionCount = 3, string title = "Supuesto tipo test") =>
        new(
            CaseKey(slug, number),
            title,
            null,
            "Enunciado común",
            30,
            [],
            PracticalCaseFormat.Test,
            [.. Enumerable.Range(1, questionCount).Select(i => CaseQuestion(slug, number, i))]);

    private static PracticalCaseContent DevelopedCase(string slug, int number) =>
        new(CaseKey(slug, number), "Supuesto", null, "Enunciado", 30, [new("Apartado", "Respuesta", [new GradingCriterionData("Criterio", 3)])]);

    private static ExamContent Exam(string slug, IReadOnlyList<QuestionContent> topicQuestions, params PracticalCaseContent[] cases) =>
        new(slug, "Programador", "Diputación", "C1", [new TopicContent("uno", 1, "Tema uno", "Bloque I", topicQuestions)], cases);

    private static QuestionContent TopicQuestion(string slug, int number) =>
        new($"{slug}/uno/{number:0000}", "¿Pregunta de tema?", "Porque sí.", "CE, art. 1", [new("A", true), new("B", false)]);

    private async Task<ImportReport> ImportAsync(ExamContent exam)
    {
        await using var db = postgres.CreateContext();
        return await new ContentImporter(db).ImportAsync([exam], dryRun: false, Ct);
    }

    [Fact]
    public async Task ImportAsync_NewTestCase_CreatesItWithItsQuestions()
    {
        var slug = UniqueSlug();

        var report = await ImportAsync(Exam(slug, [], TestCase(slug, 1, questionCount: 3)));

        report.PracticalCases.ShouldBe(new ImportCounts(1, 0, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(3, 0, 0, 0));
        await using var db = postgres.CreateContext();
        var practicalCase = await db.PracticalCases.SingleAsync(c => c.Key == CaseKey(slug), Ct);
        practicalCase.Format.ShouldBe(PracticalCaseFormat.Test);
        practicalCase.Parts.ShouldBeEmpty();
        var questions = await db.Questions.Where(q => q.PracticalCaseId == practicalCase.Id).ToListAsync(Ct);
        questions.Count.ShouldBe(3);
        questions.ShouldAllBe(q => q.TopicId == null && q.IsActive);
    }

    [Fact]
    public async Task ImportAsync_TestCaseTwice_ChangesNothing()
    {
        var slug = UniqueSlug();
        var exam = Exam(slug, [TopicQuestion(slug, 1)], TestCase(slug, 1));
        await ImportAsync(exam);

        var report = await ImportAsync(exam);

        report.PracticalCases.ShouldBe(new ImportCounts(0, 0, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(0, 0, 0, 0));
    }

    [Fact]
    public async Task ImportAsync_TestCaseQuestionTextChanged_UpdatesIt()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [], TestCase(slug, 1)));
        var changed = TestCase(slug, 1) with
        {
            Title = "Otro título",
            Questions = [CaseQuestion(slug, 1, 1, "¿Cambiada?"), CaseQuestion(slug, 1, 2), CaseQuestion(slug, 1, 3)],
        };

        var report = await ImportAsync(Exam(slug, [], changed));

        report.PracticalCases.ShouldBe(new ImportCounts(0, 1, 0, 0));
        report.Questions.ShouldBe(new ImportCounts(0, 1, 0, 0));
        await using var db = postgres.CreateContext();
        (await db.Questions.SingleAsync(q => q.Key == $"{CaseKey(slug)}/01", Ct)).Statement.ShouldBe("¿Cambiada?");
    }

    [Fact]
    public async Task ImportAsync_TestCaseQuestionRemovedAndBack_DeactivatesAndReactivatesIt()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [], TestCase(slug, 1, questionCount: 3)));

        var removed = await ImportAsync(Exam(slug, [], TestCase(slug, 1, questionCount: 2)));
        await using (var db = postgres.CreateContext())
        {
            (await db.Questions.SingleAsync(q => q.Key == $"{CaseKey(slug)}/03", Ct)).IsActive.ShouldBeFalse();
        }

        var back = await ImportAsync(Exam(slug, [], TestCase(slug, 1, questionCount: 3)));

        removed.Questions.ShouldBe(new ImportCounts(0, 0, 1, 0));
        back.Questions.ShouldBe(new ImportCounts(0, 0, 0, 1));
        await using var verify = postgres.CreateContext();
        (await verify.Questions.SingleAsync(q => q.Key == $"{CaseKey(slug)}/03", Ct)).IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task ImportAsync_TestCaseRemovedAndBack_DeactivatesAndReactivatesItAndItsQuestions()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [], TestCase(slug, 1), TestCase(slug, 2)));

        var removed = await ImportAsync(Exam(slug, [], TestCase(slug, 1)));
        await using (var db = postgres.CreateContext())
        {
            (await db.PracticalCases.SingleAsync(c => c.Key == CaseKey(slug, 2), Ct)).IsActive.ShouldBeFalse();
            (await db.Questions.Where(q => q.Key.StartsWith(CaseKey(slug, 2))).ToListAsync(Ct)).ShouldAllBe(q => !q.IsActive);
            (await db.Questions.Where(q => q.Key.StartsWith(CaseKey(slug, 1))).ToListAsync(Ct)).ShouldAllBe(q => q.IsActive);
        }

        var back = await ImportAsync(Exam(slug, [], TestCase(slug, 1), TestCase(slug, 2)));

        removed.PracticalCases.ShouldBe(new ImportCounts(0, 0, 1, 0));
        removed.Questions.ShouldBe(new ImportCounts(0, 0, 3, 0));
        back.PracticalCases.ShouldBe(new ImportCounts(0, 0, 0, 1));
        back.Questions.ShouldBe(new ImportCounts(0, 0, 0, 3));
    }

    [Fact]
    public async Task ImportAsync_TopicQuestionRemoved_DoesNotTouchTheQuestionsOfTestCases()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [TopicQuestion(slug, 1), TopicQuestion(slug, 2)], TestCase(slug, 1)));

        var report = await ImportAsync(Exam(slug, [TopicQuestion(slug, 1)], TestCase(slug, 1)));

        report.Questions.ShouldBe(new ImportCounts(0, 0, 1, 0));
        await using var db = postgres.CreateContext();
        (await db.Questions.Where(q => q.Key.StartsWith(CaseKey(slug))).ToListAsync(Ct)).ShouldAllBe(q => q.IsActive);
    }

    [Fact]
    public async Task ImportAsync_CaseChangesFormat_FailsWithoutPartialChanges()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [TopicQuestion(slug, 1)], DevelopedCase(slug, 1)));
        var changed = Exam(slug, [TopicQuestion(slug, 1) with { Statement = "¿Cambiada?" }], TestCase(slug, 1));

        var exception = await Should.ThrowAsync<ContentImportException>(() => ImportAsync(changed));

        exception.Message.ShouldContain(CaseKey(slug));
        exception.Message.ShouldContain("practical_case.format_changed");
        await using var db = postgres.CreateContext();
        (await db.PracticalCases.SingleAsync(c => c.Key == CaseKey(slug), Ct)).Format.ShouldBe(PracticalCaseFormat.Developed);
        (await db.Questions.SingleAsync(q => q.Key == $"{slug}/uno/0001", Ct)).Statement.ShouldBe("¿Pregunta de tema?");
        (await db.Questions.CountAsync(q => q.Key.StartsWith(CaseKey(slug)), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task ImportAsync_QuestionMovesFromTopicToCase_FailsWithoutPartialChanges()
    {
        var slug = UniqueSlug();
        var movingKey = $"{CaseKey(slug)}/01";
        var topicQuestion = TopicQuestion(slug, 1) with { Key = movingKey };
        await ImportAsync(Exam(slug, [topicQuestion, TopicQuestion(slug, 2)], TestCase(slug, 2)));
        var moved = Exam(slug, [TopicQuestion(slug, 2) with { Statement = "¿Cambiada?" }], TestCase(slug, 1));

        var exception = await Should.ThrowAsync<ContentImportException>(() => ImportAsync(moved));

        exception.Message.ShouldContain(movingKey);
        exception.Message.ShouldContain("question.owner_kind_changed");
        await using var db = postgres.CreateContext();
        (await db.Questions.SingleAsync(q => q.Key == movingKey, Ct)).PracticalCaseId.ShouldBeNull();
        (await db.Questions.SingleAsync(q => q.Key == $"{slug}/uno/0002", Ct)).Statement.ShouldBe("¿Pregunta de tema?");
        (await db.PracticalCases.CountAsync(c => c.Key == CaseKey(slug, 1), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task ImportAsync_QuestionMovesFromCaseToTopic_FailsWithoutPartialChanges()
    {
        var slug = UniqueSlug();
        await ImportAsync(Exam(slug, [], TestCase(slug, 1)));
        var movingKey = $"{CaseKey(slug)}/01";
        var moved = Exam(slug, [TopicQuestion(slug, 1) with { Key = movingKey }], TestCase(slug, 1, questionCount: 3) with { Questions = [CaseQuestion(slug, 1, 2), CaseQuestion(slug, 1, 3)] });

        var exception = await Should.ThrowAsync<ContentImportException>(() => ImportAsync(moved));

        exception.Message.ShouldContain("question.owner_kind_changed");
        await using var db = postgres.CreateContext();
        var question = await db.Questions.SingleAsync(q => q.Key == movingKey, Ct);
        question.TopicId.ShouldBeNull();
        question.PracticalCaseId.ShouldNotBeNull();
        question.IsActive.ShouldBeTrue();
    }
}