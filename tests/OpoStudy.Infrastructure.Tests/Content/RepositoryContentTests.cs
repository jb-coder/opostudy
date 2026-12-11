using System.Text.Json;
using System.Text.Json.Nodes;

using Json.Schema;

using OpoStudy.Domain.PracticalCases;
using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Validates the real <c>content/</c> of the repository, so invalid content fails the CI.</summary>
public sealed class RepositoryContentTests
{
    private static readonly string ContentRoot = Path.Combine(FindRepositoryRoot(), "content");

    [Theory]
    [InlineData("2026-12-01", true)]
    [InlineData("01/12/2026", false)]
    [InlineData("2026-12-1", false)]
    [InlineData("ayer", false)]
    public void JsonSchema_QuestionSourceVerifiedOn_OnlyAllowsIsoDates(string value, bool valid)
    {
        var schema = LoadSchema("topic.schema.json");
        using var document = JsonDocument.Parse(TempContent.TopicJson("tema-uno", TempContent.QuestionJson("a/tema-uno/0001", sourceVerifiedOn: value)));

        schema.Evaluate(document.RootElement).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Read_RepositoryContent_HasNoErrors()
    {
        var result = ContentReader.Read(ContentRoot);

        result.Errors.ShouldBeEmpty(string.Join(Environment.NewLine, result.Errors));
        result.Exams.ShouldNotBeEmpty();
    }

    [Fact]
    public void Read_RepositoryPracticalCases_HaveTopicSectionAndFullMarks()
    {
        const int ExamPracticalCasePoints = 25;
        var problems = new List<string>();

        foreach (var exam in ContentReader.Read(ContentRoot).Exams)
        {
            var sections = exam.Topics.Select(t => t.Section).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var practicalCase in exam.PracticalCases)
            {
                if (practicalCase.Section is null || !sections.Contains(practicalCase.Section))
                {
                    problems.Add($"{practicalCase.Key}: section '{practicalCase.Section}' is not a topic section of {exam.Slug}");
                }

                // Test cases have no rubric: they are scored like any test.
                var points = practicalCase.Parts.SelectMany(p => p.Criteria).Sum(c => c.Points);
                if (practicalCase.Format == PracticalCaseFormat.Developed && points != ExamPracticalCasePoints)
                {
                    problems.Add($"{practicalCase.Key}: {points} points instead of {ExamPracticalCasePoints}");
                }
            }
        }

        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Read_JuntaAndaluciaC12003Exam_MatchesFinalAnswerKey()
    {
        var officialExam = ContentReader.Read(ContentRoot).Exams
            .SelectMany(e => e.OfficialExamItems)
            .Single(o => o.Slug == "junta-andalucia-c12003-libre-2025");

        officialExam.Questions.Select(q => q.Number)
            .ShouldBe(Enumerable.Range(1, 100).Concat(Enumerable.Range(151, 7)));
        officialExam.Questions.Where(q => q.IsReserve).Select(q => q.Number)
            .ShouldBe(Enumerable.Range(151, 7));
        officialExam.Questions.Where(q => q.IsAnnulled).Select(q => q.Number).ShouldBe([77, 82, 155]);
        officialExam.Cases.Select(c => c.Code).ShouldBe(["A", "B", "C"]);
        officialExam.Sources.Count.ShouldBe(4);

        // The final answer key (agreement of 18-03-2025) changed question 26 to B.
        var question26 = officialExam.Questions.Single(q => q.Number == 26).Question;
        question26.Options.Select(o => o.IsCorrect).ShouldBe([false, true, false, false]);
    }

    [Fact]
    public void JsonSchema_RepositoryFiles_AreValid()
    {
        var examSchema = LoadSchema("exam.schema.json");
        var topicSchema = LoadSchema("topic.schema.json");
        var caseSchema = LoadSchema("practical-case.schema.json");
        var officialExamSchema = LoadSchema("official-exam.schema.json");
        var reviewSheetSchema = LoadSchema("review-sheet.schema.json");
        var problems = new List<string>();

        foreach (var file in Directory.EnumerateFiles(Path.Combine(ContentRoot, "exams"), "*.json", SearchOption.AllDirectories))
        {
            var schema = Path.GetFileName(file) == "exam.json" ? examSchema
                : Path.GetFileName(Path.GetDirectoryName(file)) == "practical-cases" ? caseSchema
                : Path.GetFileName(Path.GetDirectoryName(file)) == "official-exams" ? officialExamSchema
                : Path.GetFileName(Path.GetDirectoryName(file)) == "review-sheets" ? reviewSheetSchema : topicSchema;
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var result = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
            if (!result.IsValid)
            {
                var details = (result.Details ?? []).Where(d => d.Errors is not null).SelectMany(d => d.Errors!.Select(e => $"{d.InstanceLocation}: {e.Value}"));
                problems.Add($"{Path.GetRelativePath(ContentRoot, file)}: {string.Join("; ", details)}");
            }
        }

        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9", true)]
    [InlineData("https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679", true)]
    [InlineData("http://www.boe.es/buscar/act.php?id=BOE-A-2015-10565", false)]
    [InlineData("https://example.com/x", false)]
    [InlineData("javascript:alert(1)", false)]
    public void JsonSchema_QuestionSourceUrl_OnlyAllowsHttpsOnAllowedHosts(string url, bool valid)
    {
        var schema = LoadSchema("topic.schema.json");
        using var document = JsonDocument.Parse(TempContent.TopicJson("tema-uno", TempContent.QuestionJson("a/tema-uno/0001", sourceUrl: url)));

        schema.Evaluate(document.RootElement).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Read_RepositoryQuestions_LinkToTheirNormWhenItIsInTheNormsTable()
    {
        var norms = JsonSerializer.Deserialize<List<Norm>>(
            File.ReadAllText(Path.Combine(FindRepositoryRoot(), "tools", "source-links", "norms.json")),
            JsonSerializerOptions.Web)!;
        var problems = new List<string>();

        foreach (var exam in ContentReader.Read(ContentRoot).Exams)
        {
            var questions = exam.Topics.SelectMany(t => t.Questions)
                .Concat(exam.PracticalCases.SelectMany(c => c.TestQuestions))
                .Concat(exam.OfficialExamItems.SelectMany(o => o.Questions.Select(q => q.Question)));
            foreach (var question in questions)
            {
                var prefix = question.LegalReference.Split(',')[0].Trim();
                var norm = norms.FirstOrDefault(n => n.Prefix == prefix);
                if (norm is not null && question.LegalReference.Contains(',', StringComparison.Ordinal)
                    && question.SourceUrl?.StartsWith(norm.Url, StringComparison.Ordinal) != true)
                {
                    problems.Add($"{question.Key}: '{question.LegalReference}' should link to {norm.Url} but has '{question.SourceUrl}'");
                }
            }
        }

        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    private sealed record Norm(string Prefix, string Url);

    [Fact]
    public void JsonSchema_InvalidExam_IsRejected()
    {
        var schema = LoadSchema("exam.schema.json");
        using var document = JsonDocument.Parse("""{ "slug": "Mal Slug", "name": "N", "organization": "O", "group": "C1", "topics": [], "extra": true }""");

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void JsonSchema_QuestionWithoutExactlyOneCorrectOption_IsRejected(int correctCount)
    {
        var schema = LoadSchema("topic.schema.json");
        var question = TempContent.QuestionJson("a/b/0001", correctCount: correctCount);
        using var document = JsonDocument.Parse(TempContent.TopicJson("b", question));

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ValidTopicWithQuestions_IsAccepted()
    {
        var schema = LoadSchema("topic.schema.json");
        using var document = JsonDocument.Parse(TempContent.TopicJson("tema-uno", TempContent.QuestionJson("a/tema-uno/0001"), TempContent.QuestionJson("a/tema-uno/0002")));

        schema.Evaluate(document.RootElement).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void JsonSchema_WhitespaceOnlyStatement_IsRejected()
    {
        var schema = LoadSchema("topic.schema.json");
        using var document = JsonDocument.Parse(TempContent.TopicJson("tema-uno", TempContent.QuestionJson("a/tema-uno/0001", statement: "   ")));

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_WhitespaceOnlyExamName_IsRejected()
    {
        var schema = LoadSchema("exam.schema.json");
        using var document = JsonDocument.Parse("""{ "slug": "a", "name": "  ", "organization": "O", "group": "C1", "topics": [] }""");

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ValidTestCase_IsAccepted()
    {
        var schema = LoadSchema("practical-case.schema.json");
        using var document = JsonDocument.Parse(TempContent.PracticalTestCaseJson("a/practical-cases/0001", questionCount: 5));

        schema.Evaluate(document.RootElement).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void JsonSchema_CaseWithPartsAndQuestions_IsRejected()
    {
        var schema = LoadSchema("practical-case.schema.json");
        var json = JsonNode.Parse(TempContent.PracticalCaseJson("a/practical-cases/0001"))!.AsObject();
        json["questions"] = JsonNode.Parse(TempContent.PracticalTestCaseJson("a/practical-cases/0001"))!["questions"]!.DeepClone();
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_CaseWithoutPartsNorQuestions_IsRejected()
    {
        var schema = LoadSchema("practical-case.schema.json");
        var json = JsonNode.Parse(TempContent.PracticalCaseJson("a/practical-cases/0001"))!.AsObject();
        json.Remove("parts");
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(4)]
    [InlineData(41)]
    public void JsonSchema_TestCaseWithQuestionCountOutOfRange_IsRejected(int count)
    {
        var schema = LoadSchema("practical-case.schema.json");
        using var document = JsonDocument.Parse(TempContent.PracticalTestCaseJson("a/practical-cases/0001", questionCount: count));

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_TestCaseQuestionWithTwoCorrectOptions_IsRejected()
    {
        var schema = LoadSchema("practical-case.schema.json");
        var json = JsonNode.Parse(TempContent.PracticalTestCaseJson("a/practical-cases/0001"))!.AsObject();
        json["questions"]![0]!["options"]![1]!["isCorrect"] = true;
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ValidOfficialExam_IsAccepted()
    {
        var schema = LoadSchema("official-exam.schema.json");
        using var document = JsonDocument.Parse(TempContent.OfficialExamNode("junta-test-2025").ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void JsonSchema_OfficialExamWithNonHttpsSource_IsRejected()
    {
        var schema = LoadSchema("official-exam.schema.json");
        var json = TempContent.OfficialExamNode("junta-test-2025");
        json["sources"]![0]!["url"] = "http://example.org/a.pdf";
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData("durationMinutes", 241)]
    [InlineData("durationMinutes", 0)]
    [InlineData("passScore", 0)]
    [InlineData("passScore", 48.005)]
    public void JsonSchema_OfficialExamWithInvalidNumber_IsRejected(string property, double value)
    {
        var schema = LoadSchema("official-exam.schema.json");
        var json = TempContent.OfficialExamNode("junta-test-2025");
        json[property] = value;
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_OfficialExamQuestionWithTwoCorrectOptions_IsRejected()
    {
        var schema = LoadSchema("official-exam.schema.json");
        var json = TempContent.OfficialExamNode("junta-test-2025");
        json["questions"]![0]!["options"]![1]!["isCorrect"] = true;
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_OfficialExamQuestionWithoutReserveFlag_IsRejected()
    {
        var schema = LoadSchema("official-exam.schema.json");
        var json = TempContent.OfficialExamNode("junta-test-2025");
        json["questions"]![0]!.AsObject().Remove("reserve");
        using var document = JsonDocument.Parse(json.ToJsonString());

        schema.Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_OfficialExamWithBadCaseCodeOrExtraProperty_IsRejected()
    {
        var schema = LoadSchema("official-exam.schema.json");
        var badCode = TempContent.OfficialExamNode("junta-test-2025");
        badCode["cases"]![0]!["code"] = "a";
        var extra = TempContent.OfficialExamNode("junta-test-2025");
        extra["questions"]![0]!["key"] = "x";
        using var first = JsonDocument.Parse(badCode.ToJsonString());
        using var second = JsonDocument.Parse(extra.ToJsonString());

        schema.Evaluate(first.RootElement).IsValid.ShouldBeFalse();
        schema.Evaluate(second.RootElement).IsValid.ShouldBeFalse();
    }

    private static JsonDocument ReviewSheetDocument(Action<JsonObject>? mutate = null)
    {
        var sheet = JsonNode.Parse("""
            {
              "$schema": "../../../schema/review-sheet.schema.json",
              "slug": "lpac-plazos-procedimiento",
              "topic": "lpac-fases-procedimiento",
              "title": "Plazos del procedimiento",
              "sources": ["https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565"],
              "sourceVerifiedOn": "2026-12-11",
              "sections": [
                {
                  "title": "Iniciación",
                  "columns": ["Trámite", "Plazo", "Cómputo"],
                  "rows": [{ "cells": ["Subsanar la solicitud", "10 días", "Hábiles"], "reference": "Art. 68.1 LPAC" }],
                  "note": "Texto opcional bajo la tabla."
                }
              ]
            }
            """)!.AsObject();
        mutate?.Invoke(sheet);
        return JsonDocument.Parse(sheet.ToJsonString());
    }

    [Fact]
    public void JsonSchema_ValidReviewSheet_IsAccepted()
    {
        using var document = ReviewSheetDocument();

        LoadSchema("review-sheet.schema.json").Evaluate(document.RootElement).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("NotKebab")]
    [InlineData("ab")]
    public void JsonSchema_ReviewSheetWithInvalidSlug_IsRejected(string slug)
    {
        using var document = ReviewSheetDocument(s => s["slug"] = slug);

        LoadSchema("review-sheet.schema.json").Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ReviewSheetWithSourceNotFromBoe_IsRejected()
    {
        using var document = ReviewSheetDocument(s => s["sources"] = new JsonArray("https://example.org/x"));

        LoadSchema("review-sheet.schema.json").Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ReviewSheetWithSingleColumn_IsRejected()
    {
        using var document = ReviewSheetDocument(s => s["sections"]![0]!["columns"] = new JsonArray("Trámite"));

        LoadSchema("review-sheet.schema.json").Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void JsonSchema_ReviewSheetWithUnknownProperty_IsRejected()
    {
        using var document = ReviewSheetDocument(s => s["extra"] = 1);

        LoadSchema("review-sheet.schema.json").Evaluate(document.RootElement).IsValid.ShouldBeFalse();
    }

    private static JsonSchema LoadSchema(string name) =>
        JsonSchema.FromText(File.ReadAllText(Path.Combine(ContentRoot, "schema", name)));

    internal static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "OpoStudy.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("No se encuentra OpoStudy.slnx subiendo desde el directorio de ejecución.");
    }
}