using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class OfficialExamQuestionOwnerTests
{
    private static Question NewOfficialQuestion(Guid officialExamId) =>
        Question.CreateForOfficialExam(officialExamId, "official/test/001", "Statement?", "Explanation", "Plantilla definitiva", QuestionTests.Options());

    [Fact]
    public void CreateForOfficialExam_SetsOnlyTheOfficialExamOwner()
    {
        var examId = Guid.CreateVersion7();

        var question = NewOfficialQuestion(examId);

        question.OfficialExamId.ShouldBe(examId);
        question.TopicId.ShouldBeNull();
        question.PracticalCaseId.ShouldBeNull();
        question.IsOfficialExamQuestion.ShouldBeTrue();
        question.IsPracticalCaseQuestion.ShouldBeFalse();
    }

    [Fact]
    public void Create_TopicQuestion_IsNotAnOfficialExamQuestion()
    {
        QuestionTests.NewQuestion().IsOfficialExamQuestion.ShouldBeFalse();
    }

    [Fact]
    public void UpdateForOfficialExam_WithNewTexts_UpdatesThem()
    {
        var examId = Guid.CreateVersion7();
        var question = NewOfficialQuestion(examId);

        question.UpdateForOfficialExam(examId, "New?", "E2", "R2", QuestionTests.Options(correct: 2));

        question.Statement.ShouldBe("New?");
        question.CorrectOption.Order.ShouldBe(2);
    }

    [Fact]
    public void Update_OnOfficialExamQuestion_ThrowsOwnerKindChanged()
    {
        var question = NewOfficialQuestion(Guid.CreateVersion7());

        var ex = Should.Throw<DomainRuleException>(() =>
            question.Update(Guid.CreateVersion7(), "New?", "E", "R", QuestionTests.Options()));

        ex.Code.ShouldBe("question.owner_kind_changed");
        question.Statement.ShouldBe("Statement?");
    }

    [Fact]
    public void UpdateForPracticalCase_OnOfficialExamQuestion_ThrowsOwnerKindChanged()
    {
        var question = NewOfficialQuestion(Guid.CreateVersion7());

        var ex = Should.Throw<DomainRuleException>(() =>
            question.UpdateForPracticalCase(Guid.CreateVersion7(), "New?", "E", "R", QuestionTests.Options()));

        ex.Code.ShouldBe("question.owner_kind_changed");
    }

    [Fact]
    public void UpdateForOfficialExam_OnTopicQuestion_ThrowsOwnerKindChanged()
    {
        var question = QuestionTests.NewQuestion();

        var ex = Should.Throw<DomainRuleException>(() =>
            question.UpdateForOfficialExam(Guid.CreateVersion7(), "New?", "E", "R", QuestionTests.Options()));

        ex.Code.ShouldBe("question.owner_kind_changed");
        question.OfficialExamId.ShouldBeNull();
    }
}