using System.Text.Json.Nodes;

using OpoStudy.Domain.PracticalCases;
using OpoStudy.Infrastructure.Content;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Reading of the practical cases of test format (spec 0038).</summary>
public sealed class ContentReaderTestCaseTests
{
    private const string Exam = "exam-a";
    private const string CaseKey = "exam-a/practical-cases/0007";
    private const string CaseFile = $"exams/{Exam}/practical-cases/0007-tipo-test.json";

    private static TempContent NewContent(string caseJson)
    {
        var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));
        content.WritePracticalCase(Exam, "0007-tipo-test", caseJson);
        return content;
    }

    [Fact]
    public void Read_ValidTestCase_ReturnsItWithItsQuestionsInOrder()
    {
        using var content = NewContent(TempContent.PracticalTestCaseJson(CaseKey, questionCount: 6, section: "Bloque II-A"));

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldBeEmpty(string.Join(Environment.NewLine, result.Errors));
        var practicalCase = result.Exams.ShouldHaveSingleItem().PracticalCases.ShouldHaveSingleItem();
        practicalCase.Format.ShouldBe(PracticalCaseFormat.Test);
        practicalCase.Parts.ShouldBeEmpty();
        practicalCase.TestQuestions.Select(q => q.Key).ShouldBe([.. Enumerable.Range(1, 6).Select(i => $"{CaseKey}/{i:00}")]);
    }

    [Fact]
    public void Read_DevelopedCase_HasDevelopedFormatAndNoQuestions()
    {
        using var content = NewContent(TempContent.PracticalCaseJson(CaseKey));

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldBeEmpty();
        var practicalCase = result.Exams.ShouldHaveSingleItem().PracticalCases.ShouldHaveSingleItem();
        practicalCase.Format.ShouldBe(PracticalCaseFormat.Developed);
        practicalCase.TestQuestions.ShouldBeEmpty();
    }

    [Fact]
    public void Read_CaseWithPartsAndQuestions_ReportsRoot()
    {
        var json = JsonNode.Parse(TempContent.PracticalCaseJson(CaseKey))!.AsObject();
        json["questions"] = JsonNode.Parse(TempContent.PracticalTestCaseJson(CaseKey))!["questions"]!.DeepClone();
        using var content = NewContent(json.ToJsonString());

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.File.ShouldBe(CaseFile);
        error.Path.ShouldBe("$");
        result.Exams.ShouldBeEmpty();
    }

    [Fact]
    public void Read_CaseWithoutPartsNorQuestions_ReportsRoot()
    {
        var json = JsonNode.Parse(TempContent.PracticalCaseJson(CaseKey))!.AsObject();
        json.Remove("parts");
        using var content = NewContent(json.ToJsonString());

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.File.ShouldBe(CaseFile);
        error.Path.ShouldBe("$");
    }

    [Fact]
    public void Read_QuestionKeyWithAnotherPrefix_ReportsKeyPath()
    {
        using var content = NewContent(TempContent.PracticalTestCaseJson(CaseKey, questionKey: i => i == 5 ? "exam-a/practical-cases/0008/05" : $"{CaseKey}/{i:00}"));

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.File.ShouldBe(CaseFile);
        error.Path.ShouldBe("$.questions[4].key");
        error.Message.ShouldContain("practical_case.invalid_question_key");
    }

    [Fact]
    public void Read_QuestionKeysOutOfOrder_ReportsKeyPath()
    {
        using var content = NewContent(TempContent.PracticalTestCaseJson(CaseKey, questionKey: i => i == 3 ? $"{CaseKey}/04" : i == 4 ? $"{CaseKey}/03" : $"{CaseKey}/{i:00}"));

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Path.ShouldBe("$.questions[3].key");
        error.Message.ShouldContain("practical_case.questions_out_of_order");
    }

    [Fact]
    public void Read_RepeatedQuestionKeyInsideTheCase_ReportsIt()
    {
        using var content = NewContent(TempContent.PracticalTestCaseJson(CaseKey, questionKey: i => i == 2 ? $"{CaseKey}/01" : $"{CaseKey}/{i:00}"));

        var result = ContentReader.Read(content.Root);

        result.Errors.ShouldContain(e => e.Path == "$.questions[1].key" && e.Message.Contains("repetida", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(41)]
    public void Read_QuestionCountOutOfRange_ReportsQuestionsPath(int count)
    {
        using var content = NewContent(TempContent.PracticalTestCaseJson(CaseKey, questionCount: count));

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Path.ShouldBe("$.questions");
        error.Message.ShouldContain("practical_case.invalid_question_count");
    }

    [Fact]
    public void Read_QuestionWithTwoCorrectOptions_ReportsOptionsPath()
    {
        var json = JsonNode.Parse(TempContent.PracticalTestCaseJson(CaseKey))!.AsObject();
        json["questions"]![1]!["options"]![1]!["isCorrect"] = true;
        using var content = NewContent(json.ToJsonString());

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.File.ShouldBe(CaseFile);
        error.Path.ShouldBe("$.questions[1].options");
        error.Message.ShouldContain("question.multiple_correct_options");
    }

    [Fact]
    public void Read_QuestionKeyRepeatedFromATopic_ReportsTheCaseFile()
    {
        using var content = new TempContent();
        content.WriteExam(Exam, ("uno", 1));
        content.WriteTopic(Exam, "uno", TempContent.QuestionJson($"{CaseKey}/02"));
        content.WritePracticalCase(Exam, "0007-tipo-test", TempContent.PracticalTestCaseJson(CaseKey));

        var result = ContentReader.Read(content.Root);

        var error = result.Errors.ShouldHaveSingleItem();
        error.File.ShouldBe(CaseFile);
        error.Path.ShouldBe("$.questions[1].key");
        error.Message.ShouldContain("exams/exam-a/topics/uno.json");
    }
}