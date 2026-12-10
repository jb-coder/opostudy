using System.Text.Json.Nodes;

using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Reading of the official exams (spec 0060).</summary>
public sealed class ContentReaderOfficialExamTests
{
    private const string Exam = "exam-a";
    private const string Slug = "junta-test-2025";
    private const string File = $"exams/{Exam}/official-exams/{Slug}.json";

    private static TempContent NewContent(JsonObject official, string fileName = Slug)
    {
        var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));
        content.WriteOfficialExam(Exam, fileName, official.ToJsonString());
        return content;
    }

    private static JsonObject Valid() => TempContent.OfficialExamNode(Slug);

    private static IReadOnlyList<ContentError> ReadErrors(JsonObject official, string fileName = Slug)
    {
        using var content = NewContent(official, fileName);
        return ContentReader.Read(content.Root).Errors;
    }

    [Fact]
    public void Read_ValidOfficialExam_ReturnsItWithKeysBuiltFromSlugAndNumber()
    {
        using var content = NewContent(Valid());

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldBeEmpty(string.Join(Environment.NewLine, result.Errors));
        var official = result.Exams.ShouldHaveSingleItem().OfficialExamItems.ShouldHaveSingleItem();
        official.Slug.ShouldBe(Slug);
        official.HeldOn.ShouldBe(new DateOnly(2025, 2, 22));
        official.DurationMinutes.ShouldBe(60);
        official.PassScore.ShouldBe(6m);
        official.Parts.Count.ShouldBe(2);
        official.Parts[1].PassScore.ShouldBeNull();
        official.Cases.ShouldHaveSingleItem().Code.ShouldBe("A");
        official.Questions.Select(q => q.Number).ShouldBe([1, 2, 3, 101, 4, 5, 102]);
        official.Questions.Select(q => q.Question.Key).First().ShouldBe($"official/{Slug}/001");
        official.Questions.Single(q => q.Number == 101).Question.Key.ShouldBe($"official/{Slug}/101");
        official.Questions.Single(q => q.Number == 4).CaseCode.ShouldBe("A");
        official.Questions.Single(q => q.Number == 101).IsReserve.ShouldBeTrue();
    }

    [Fact]
    public void Read_ExamWithoutOfficialExams_HasNone()
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));

        var result = ContentReader.Read(content.Root);

        result.Exams.ShouldHaveSingleItem().OfficialExamItems.ShouldBeEmpty();
    }

    [Fact]
    public void Read_RepeatedQuestionNumber_ReportsIt()
    {
        var official = Valid();
        official["questions"]![1]!["number"] = 1;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("repetido"));
    }

    [Fact]
    public void Read_QuestionWithUnknownPart_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!["part"] = 9;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("official_exam.invalid_questions") && e.Message.Contains("parte 9"));
    }

    [Fact]
    public void Read_QuestionWithUnknownCase_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!["case"] = "Z";

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("supuesto 'Z'"));
    }

    [Fact]
    public void Read_OrdinaryQuestionsDifferentFromOrdinaryCount_ReportsIt()
    {
        var official = Valid();
        official["parts"]![0]!["ordinaryCount"] = 4;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("tiene 3 preguntas ordinarias y debería tener 4"));
    }

    [Fact]
    public void Read_PartPassScoreAboveItsMax_ReportsIt()
    {
        var official = Valid();
        official["parts"]![0]!["passScore"] = 7;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Path == "$.parts" && e.Message.Contains("official_exam.invalid_parts"));
    }

    [Fact]
    public void Read_ExamPassScoreAboveTheSumOfTheParts_ReportsIt()
    {
        var official = Valid();
        official["passScore"] = 10.5;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Path == "$.passScore");
    }

    [Fact]
    public void Read_PartWithoutEvaluableQuestions_ReportsIt()
    {
        var official = Valid();
        official["parts"]![1]!["ordinaryCount"] = 2;
        official["questions"]![4]!["annulled"] = true;
        official["questions"]![5]!["annulled"] = true;
        official["questions"]![6]!["annulled"] = true;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("ninguna pregunta evaluable"));
    }

    [Fact]
    public void Read_NonHttpsSourceUrl_ReportsIt()
    {
        var official = Valid();
        official["sources"]![0]!["url"] = "http://example.org/a.pdf";

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Path == "$.sources");
    }

    [Fact]
    public void Read_SlugDifferentFromTheFileName_ReportsIt()
    {
        var errors = ReadErrors(Valid(), fileName: "other-name");

        errors.ShouldContain(e => e.Path == "$.slug" && e.Message.Contains("no coincide"));
    }

    [Fact]
    public void Read_QuestionWithoutExactlyOneCorrectOption_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!["options"]![1]!["isCorrect"] = true;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Path == "$.questions[0].options");
    }

    [Fact]
    public void Read_UnknownProperty_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!["extra"] = 1;

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("Propiedad desconocida 'extra'"));
    }

    [Fact]
    public void Read_MissingReserveFlag_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!.AsObject().Remove("reserve");

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("Faltan propiedades obligatorias"));
    }

    [Fact]
    public void Read_OutdatedNoteTooLong_ReportsIt()
    {
        var official = Valid();
        official["questions"]![0]!["outdatedNote"] = new string('x', 1001);

        var errors = ReadErrors(official);

        errors.ShouldContain(e => e.File == File && e.Message.Contains("official_exam.invalid_questions"));
    }

    [Fact]
    public void Read_OfficialExamKeyRepeatedByAnotherQuestion_ReportsIt()
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));
        content.WriteTopic(Exam, "uno", TempContent.QuestionJson($"official/{Slug}/001"));
        content.WriteOfficialExam(Exam, Slug, Valid().ToJsonString());

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldContain(e => e.Message.Contains($"official/{Slug}/001") && e.Message.Contains("repetida"));
    }

    [Fact]
    public void Read_OfficialExamFile_IsAllowedByTheStructureCheck()
    {
        using var content = NewContent(Valid());

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldNotContain(e => e.Message.Contains("fuera de la estructura"));
    }

    [Fact]
    public void Read_InvalidOfficialExamWhenExamJsonIsBroken_StillReportsItsErrors()
    {
        var official = Valid();
        official["durationMinutes"] = 0;
        using var content = new TempContent();
        content.Write($"exams/{Exam}/exam.json", "{ not json");
        content.WriteOfficialExam(Exam, Slug, official.ToJsonString());

        var errors = ContentReader.Read(content.Root).Errors;

        errors.ShouldContain(e => e.File == File && e.Path == "$.durationMinutes");
    }
}