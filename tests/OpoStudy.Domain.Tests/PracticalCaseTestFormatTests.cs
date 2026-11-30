using OpoStudy.Domain.Common;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class PracticalCaseTestFormatTests
{
    private static readonly Guid ExamId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static PracticalCase NewTestCase() =>
        PracticalCase.CreateTest(ExamId, "test/practical-cases/0100", "Title", null, "Statement", 30);

    private static PracticalCase NewDevelopedCase() =>
        PracticalCase.Create(ExamId, "test/practical-cases/0001", "Title", null, "Statement", 30, [new("S", "M", [new GradingCriterionData("C", 2)])]);

    private static Question NewCaseQuestion(Guid practicalCaseId) =>
        Question.CreateForPracticalCase(practicalCaseId, "test/practical-cases/0100/01", "Statement?", "Explanation", "PostgreSQL 17, 7.2", QuestionTests.Options());

    [Fact]
    public void CreateTest_WithValidData_CreatesActiveCaseWithoutParts()
    {
        var practicalCase = NewTestCase();

        practicalCase.Format.ShouldBe(PracticalCaseFormat.Test);
        practicalCase.IsActive.ShouldBeTrue();
        practicalCase.Parts.ShouldBeEmpty();
        practicalCase.MaxPoints.ShouldBe(0);
    }

    [Fact]
    public void Create_Developed_HasDevelopedFormat() =>
        NewDevelopedCase().Format.ShouldBe(PracticalCaseFormat.Developed);

    [Fact]
    public void CreateTest_WithBlankStatement_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() => PracticalCase.CreateTest(ExamId, "k", "T", null, " ", 30));

        ex.Code.ShouldBe("practical_case.invalid_statement");
    }

    [Fact]
    public void UpdateTest_WithNewTexts_ChangesThem()
    {
        var practicalCase = NewTestCase();

        practicalCase.UpdateTest(ExamId, "New title", "Block", "New statement", 40);

        practicalCase.Title.ShouldBe("New title");
        practicalCase.Section.ShouldBe("Block");
        practicalCase.Statement.ShouldBe("New statement");
        practicalCase.EstimatedMinutes.ShouldBe(40);
    }

    [Fact]
    public void Update_OnTestCase_ThrowsFormatChangedAndKeepsTheCase()
    {
        var practicalCase = NewTestCase();

        var ex = Should.Throw<DomainRuleException>(() =>
            practicalCase.Update(ExamId, "Other", null, "Other statement", 40, [new("S", "M", [new GradingCriterionData("C", 2)])]));

        ex.Code.ShouldBe("practical_case.format_changed");
        practicalCase.Title.ShouldBe("Title");
        practicalCase.Parts.ShouldBeEmpty();
    }

    [Fact]
    public void UpdateTest_OnDevelopedCase_ThrowsFormatChangedAndKeepsTheCase()
    {
        var practicalCase = NewDevelopedCase();

        var ex = Should.Throw<DomainRuleException>(() => practicalCase.UpdateTest(ExamId, "Other", null, "Other statement", 40));

        ex.Code.ShouldBe("practical_case.format_changed");
        practicalCase.Title.ShouldBe("Title");
        practicalCase.Parts.Count.ShouldBe(1);
    }

    [Fact]
    public void CreateForPracticalCase_WithValidData_HasCaseAndNoTopic()
    {
        var caseId = Guid.CreateVersion7();

        var question = NewCaseQuestion(caseId);

        question.PracticalCaseId.ShouldBe(caseId);
        question.TopicId.ShouldBeNull();
        question.IsPracticalCaseQuestion.ShouldBeTrue();
        question.IsActive.ShouldBeTrue();
        question.Options.Count.ShouldBe(4);
    }

    [Fact]
    public void Create_TopicQuestion_IsNotAPracticalCaseQuestion()
    {
        var question = QuestionTests.NewQuestion();

        question.TopicId.ShouldNotBeNull();
        question.PracticalCaseId.ShouldBeNull();
        question.IsPracticalCaseQuestion.ShouldBeFalse();
    }

    [Fact]
    public void Update_OnPracticalCaseQuestion_ThrowsOwnerKindChanged()
    {
        var question = NewCaseQuestion(Guid.CreateVersion7());

        var ex = Should.Throw<DomainRuleException>(() =>
            question.Update(Guid.CreateVersion7(), "New?", "E", "R", QuestionTests.Options()));

        ex.Code.ShouldBe("question.owner_kind_changed");
        question.Statement.ShouldBe("Statement?");
        question.TopicId.ShouldBeNull();
    }

    [Fact]
    public void UpdateForPracticalCase_OnTopicQuestion_ThrowsOwnerKindChanged()
    {
        var question = QuestionTests.NewQuestion();

        var ex = Should.Throw<DomainRuleException>(() =>
            question.UpdateForPracticalCase(Guid.CreateVersion7(), "New?", "E", "R", QuestionTests.Options()));

        ex.Code.ShouldBe("question.owner_kind_changed");
        question.Statement.ShouldBe("Statement?");
        question.PracticalCaseId.ShouldBeNull();
    }

    [Fact]
    public void UpdateForPracticalCase_OnPracticalCaseQuestion_ChangesTexts()
    {
        var caseId = Guid.CreateVersion7();
        var question = NewCaseQuestion(caseId);

        question.UpdateForPracticalCase(caseId, "New?", "New explanation", "New ref", QuestionTests.Options(correct: 1));

        question.Statement.ShouldBe("New?");
        question.CorrectOption.Order.ShouldBe(1);
    }

    [Fact]
    public void CreateForPracticalCase_QuizAttempt_HasCaseAndNoTopic()
    {
        var caseId = Guid.CreateVersion7();
        var q1 = NewCaseQuestion(caseId);
        var q2 = NewCaseQuestion(caseId);

        var attempt = QuizAttempt.CreateForPracticalCase(UserId, ExamId, caseId, [q1.Id, q2.Id], Now);

        attempt.Mode.ShouldBe(QuizMode.PracticalCase);
        attempt.PracticalCaseId.ShouldBe(caseId);
        attempt.TopicId.ShouldBeNull();
        attempt.Answers.Select(a => a.QuestionId).ShouldBe([q1.Id, q2.Id]);
    }

    [Fact]
    public void CreateForPracticalCase_QuizAttempt_WithNoQuestions_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            QuizAttempt.CreateForPracticalCase(UserId, ExamId, Guid.CreateVersion7(), [], Now));

        ex.Code.ShouldBe("quiz.invalid_question_count");
    }

    [Fact]
    public void CreateForPracticalCase_QuizAttempt_WithDuplicates_ThrowsDomainRule()
    {
        var question = NewCaseQuestion(Guid.CreateVersion7());

        var ex = Should.Throw<DomainRuleException>(() =>
            QuizAttempt.CreateForPracticalCase(UserId, ExamId, Guid.CreateVersion7(), [question.Id, question.Id], Now));

        ex.Code.ShouldBe("quiz.duplicate_questions");
    }

    [Fact]
    public void Create_WithPracticalCaseMode_ThrowsInvalidMode()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            QuizAttempt.Create(UserId, ExamId, null, QuizMode.PracticalCase, [Guid.CreateVersion7()], Now));

        ex.Code.ShouldBe("quiz.invalid_mode");
    }

    [Fact]
    public void Answer_LastQuestionOfAPracticalCaseQuiz_FinishesIt()
    {
        var caseId = Guid.CreateVersion7();
        var q1 = NewCaseQuestion(caseId);
        var q2 = NewCaseQuestion(caseId);
        var attempt = QuizAttempt.CreateForPracticalCase(UserId, ExamId, caseId, [q1.Id, q2.Id], Now);

        var first = attempt.Answer(q1, q1.CorrectOption.Id, Now);
        attempt.IsFinished.ShouldBeFalse();
        var second = attempt.Answer(q2, q2.Options.First(o => !o.IsCorrect).Id, Now);

        first.IsCorrect.ShouldBeTrue();
        second.IsCorrect.ShouldBeFalse();
        attempt.IsFinished.ShouldBeTrue();
        attempt.CorrectCount.ShouldBe(1);
        attempt.IncorrectCount.ShouldBe(1);
    }
}