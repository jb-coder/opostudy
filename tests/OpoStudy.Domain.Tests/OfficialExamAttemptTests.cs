using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class OfficialExamAttemptTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static QuizAttempt Start(OfficialExamFixture fixture) => QuizAttempt.CreateOfficialExam(UserId, fixture.Exam, Now);

    private static Dictionary<Guid, Guid> Select(OfficialExamFixture fixture, IEnumerable<int> correct, IEnumerable<int> wrong)
    {
        var selections = new Dictionary<Guid, Guid>();
        foreach (var number in correct)
        {
            selections[fixture.Id(number)] = fixture.CorrectOption(number);
        }

        foreach (var number in wrong)
        {
            selections[fixture.Id(number)] = fixture.WrongOption(number);
        }

        return selections;
    }

    private static OfficialExam ExamOf(int questionCount)
    {
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", Math.Min(questionCount, 200), Math.Min(questionCount, 200), null, 3)], passScore: 1m);
        exam.SetQuestions([.. Enumerable.Range(1, questionCount).Select(n => OfficialExamTests.Data(n, 1))]);
        return exam;
    }

    [Fact]
    public void CreateOfficialExam_WithC12003Exam_CreatesAnAttemptWith107QuestionsInQuestionnaireOrder()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        var attempt = Start(fixture);

        attempt.Mode.ShouldBe(QuizMode.OfficialExam);
        attempt.TopicId.ShouldBeNull();
        attempt.ExamId.ShouldBe(fixture.Exam.ExamId);
        attempt.OfficialExamId.ShouldBe(fixture.Exam.Id);
        attempt.OfficialExamDuration.ShouldBe(TimeSpan.FromMinutes(180));
        attempt.DeadlineAt.ShouldBe(Now.AddMinutes(180));
        attempt.Score.ShouldBeNull();
        attempt.Answers.Count.ShouldBe(107);
        attempt.Answers.Select(a => a.QuestionId).ShouldBe([.. fixture.Exam.OrderedQuestions.Select(q => q.QuestionId)]);
    }

    [Fact]
    public void CreateOfficialExam_With200Questions_IsAccepted()
    {
        QuizAttempt.CreateOfficialExam(UserId, ExamOf(200), Now).Answers.Count.ShouldBe(200);
    }

    [Fact]
    public void CreateOfficialExam_WithMoreThan100Questions_IsNotLimitedByTheRegularQuizMaximum()
    {
        QuizAttempt.CreateOfficialExam(UserId, ExamOf(101), Now).Answers.Count.ShouldBe(101);
    }

    [Fact]
    public void Create_WithOfficialExamMode_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            QuizAttempt.Create(UserId, Guid.CreateVersion7(), null, QuizMode.OfficialExam, [Guid.CreateVersion7()], Now));

        ex.Code.ShouldBe("quiz.invalid_mode");
    }

    [Fact]
    public void Answer_OnOfficialExam_ThrowsAnswerRequiresSubmission()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        var ex = Should.Throw<DomainRuleException>(() => attempt.Answer(fixture.Questions[1], fixture.CorrectOption(1), Now));

        ex.Code.ShouldBe("mock_exam.answer_requires_submission");
    }

    [Fact]
    public void SubmitOfficialExam_WithMixedAnswers_SetsScoreAndPassedAndCountsBlanks()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var attempt = Start(fixture);
        var selections = Select(fixture, Enumerable.Range(1, 50), Enumerable.Range(51, 15));

        attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], selections, Now.AddMinutes(90));

        attempt.IsFinished.ShouldBeTrue();
        attempt.Score.ShouldBe(54.00m);
        attempt.OfficialExamPassed.ShouldBe(false);
        attempt.Passed.ShouldBeFalse();
        attempt.CorrectCount.ShouldBe(50);
        attempt.IncorrectCount.ShouldBe(15);
        attempt.BlankCount.ShouldBe(107 - 65);
        attempt.IsSubmittedLate.ShouldBeFalse();
    }

    [Fact]
    public void SubmitOfficialExam_PassingBothParts_SetsPassed()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var attempt = Start(fixture);
        var selections = Select(fixture, [.. Enumerable.Range(1, 60), .. Enumerable.Range(83, 15)], []);

        attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], selections, Now);

        attempt.Score.ShouldBe(72m + 18m); // 60 x 1.2 + 15 x 1.2
        attempt.OfficialExamPassed.ShouldBe(true);
        attempt.Passed.ShouldBeTrue();
    }

    [Fact]
    public void SubmitOfficialExam_ReturnsOnlyTheAnsweredQuestionsThatCount()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var attempt = Start(fixture);

        // 1 and 76 count; 77 and 155 are annulled; 151 is an unused reserve; 156 replaces an annulled question.
        var submitted = attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], Select(fixture, [1, 77, 155, 156], [76, 151]), Now);

        submitted.Select(s => s.QuestionId).ShouldBe([fixture.Id(1), fixture.Id(76), fixture.Id(156)], ignoreOrder: true);
        submitted.Single(s => s.QuestionId == fixture.Id(76)).IsCorrect.ShouldBeFalse();
        submitted.Single(s => s.QuestionId == fixture.Id(1)).IsCorrect.ShouldBeTrue();
    }

    [Fact]
    public void SubmitOfficialExam_WithoutAnswers_ScoresZero()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        var submitted = attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], new Dictionary<Guid, Guid>(), Now);

        submitted.ShouldBeEmpty();
        attempt.Score.ShouldBe(0m);
        attempt.OfficialExamPassed.ShouldBe(false);
        attempt.BlankCount.ShouldBe(107);
    }

    [Fact]
    public void SubmitOfficialExam_WithAForeignQuestion_ThrowsAndRecordsNothing()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);
        var foreign = QuestionTests.NewQuestion();
        var selections = Select(fixture, [1], []);
        selections[foreign.Id] = foreign.Options[0].Id;

        var ex = Should.Throw<DomainRuleException>(() =>
            attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values, foreign], selections, Now));

        ex.Code.ShouldBe("quiz.foreign_question");
        attempt.IsFinished.ShouldBeFalse();
        attempt.Answers.ShouldAllBe(a => !a.IsAnswered);
        attempt.Score.ShouldBeNull();
        attempt.OfficialExamPassed.ShouldBeNull();
    }

    [Fact]
    public void SubmitOfficialExam_WithAForeignOption_ThrowsAndRecordsNothing()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);
        var selections = Select(fixture, [1], []);
        selections[fixture.Id(2)] = fixture.CorrectOption(3);

        var ex = Should.Throw<DomainRuleException>(() =>
            attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], selections, Now));

        ex.Code.ShouldBe("quiz.foreign_option");
        attempt.Answers.ShouldAllBe(a => !a.IsAnswered);
    }

    [Fact]
    public void SubmitOfficialExam_Twice_ThrowsFinished()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);
        attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], new Dictionary<Guid, Guid>(), Now);

        var ex = Should.Throw<DomainRuleException>(() =>
            attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], new Dictionary<Guid, Guid>(), Now));

        ex.Code.ShouldBe("quiz.finished");
    }

    [Fact]
    public void SubmitOfficialExam_OnAnotherExam_ThrowsNotOfficialExam()
    {
        var fixture = OfficialExamFixture.Create();
        var other = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        var ex = Should.Throw<DomainRuleException>(() =>
            attempt.SubmitOfficialExam(other.Exam, [.. fixture.Questions.Values], new Dictionary<Guid, Guid>(), Now));

        ex.Code.ShouldBe("quiz.not_official_exam");
    }

    [Fact]
    public void SubmitOfficialExam_OnARegularQuiz_ThrowsNotOfficialExam()
    {
        var fixture = OfficialExamFixture.Create();
        var question = QuestionTests.NewQuestion();
        var quiz = QuizAttempt.Create(UserId, Guid.CreateVersion7(), null, QuizMode.Random, [question.Id], Now);

        var ex = Should.Throw<DomainRuleException>(() =>
            quiz.SubmitOfficialExam(fixture.Exam, [question], new Dictionary<Guid, Guid>(), Now));

        ex.Code.ShouldBe("quiz.not_official_exam");
    }

    [Fact]
    public void Submit_OnOfficialExam_ThrowsNotMockExam()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        var ex = Should.Throw<DomainRuleException>(() =>
            attempt.Submit([.. fixture.Questions.Values], new Dictionary<Guid, Guid>(), Now));

        ex.Code.ShouldBe("quiz.not_mock_exam");
    }

    [Fact]
    public void SubmitOfficialExam_AfterDeadlineAndGrace_IsSubmittedLate()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        attempt.SubmitOfficialExam(
            fixture.Exam,
            [.. fixture.Questions.Values],
            new Dictionary<Guid, Guid>(),
            Now.AddMinutes(180).Add(Limits.MockExamSubmissionGrace).AddSeconds(1));

        attempt.IsSubmittedLate.ShouldBeTrue();
    }

    [Fact]
    public void DeadlineAt_UsesTheCopyOfTheDurationNotTheCurrentOneOfTheExam()
    {
        var fixture = OfficialExamFixture.Create();
        var attempt = Start(fixture);

        fixture.Exam.Update(
            fixture.Exam.Title,
            fixture.Exam.Organization,
            fixture.Exam.CallReference,
            fixture.Exam.HeldOn,
            60,
            fixture.Exam.PassScore,
            fixture.Exam.Sources,
            fixture.Exam.Parts,
            fixture.Exam.Cases);

        attempt.DeadlineAt.ShouldBe(Now.AddMinutes(180));
    }

    [Fact]
    public void SubmitOfficialExam_WithConfidences_StoresThemOnlyOnAnsweredQuestions()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var attempt = Start(fixture);
        var selections = Select(fixture, [1, 2], []);
        var confidences = new Dictionary<Guid, AnswerConfidence>
        {
            [fixture.Questions[1].Id] = AnswerConfidence.Unsure,
            [fixture.Questions[3].Id] = AnswerConfidence.Sure,
        };

        attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], selections, Now, confidences);

        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[1].Id).Confidence.ShouldBe(AnswerConfidence.Unsure);
        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[2].Id).Confidence.ShouldBeNull();
        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[3].Id).Confidence.ShouldBeNull();
    }

    [Fact]
    public void SubmitOfficialExam_WithTimesSpent_StoresThemOnlyOnAnsweredQuestions()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var attempt = Start(fixture);
        var selections = Select(fixture, [1, 2], []);
        var times = new Dictionary<Guid, int>
        {
            [fixture.Questions[1].Id] = 30_000,
            [fixture.Questions[3].Id] = 10_000,
        };

        attempt.SubmitOfficialExam(fixture.Exam, [.. fixture.Questions.Values], selections, Now, timesSpentMs: times);

        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[1].Id).TimeSpentMs.ShouldBe(30_000);
        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[2].Id).TimeSpentMs.ShouldBeNull();
        attempt.Answers.Single(a => a.QuestionId == fixture.Questions[3].Id).TimeSpentMs.ShouldBeNull();
    }
}
