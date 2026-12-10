using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class OfficialExamScoringTests
{
    private static Dictionary<Guid, bool> Outcomes(OfficialExamFixture fixture, IEnumerable<int> correct, IEnumerable<int> incorrect)
    {
        var outcomes = new Dictionary<Guid, bool>();
        foreach (var number in correct)
        {
            outcomes[fixture.Id(number)] = true;
        }

        foreach (var number in incorrect)
        {
            outcomes[fixture.Id(number)] = false;
        }

        return outcomes;
    }

    /// <summary>The numbers of the questions that count in part 2 (with 77, 82 and 155 annulled: 76, 78-81, 83-100, 156 and 157).</summary>
    private static List<int> Part2Numbers(OfficialExamFixture fixture)
    {
        var evaluable = fixture.Exam.EvaluableQuestionIds(2).ToHashSet();
        return [.. fixture.Questions.Where(q => evaluable.Contains(q.Value.Id)).Select(q => q.Key).Order()];
    }

    [Fact]
    public void Calculate_SpecExample_Part1WithFiftyCorrectFifteenWrongTenBlank()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var outcomes = Outcomes(fixture, Enumerable.Range(1, 50), Enumerable.Range(51, 15));

        var score = OfficialExamScoring.Calculate(fixture.Exam, outcomes);

        var part1 = score.Parts.Single(p => p.Number == 1);
        part1.EvaluableCount.ShouldBe(75);
        part1.Correct.ShouldBe(50);
        part1.Incorrect.ShouldBe(15);
        part1.Blank.ShouldBe(10);
        part1.ValuePerCorrect.ShouldBe(1.2m);
        part1.Score.ShouldBe(54.00m); // 1.2 x (50 - 15 / 3)
    }

    [Fact]
    public void Calculate_SpecExample_PassesWithTheTotalAndBothMinimums()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var part2 = Part2Numbers(fixture);
        var outcomes = Outcomes(fixture, Enumerable.Range(1, 50).Concat(part2.Take(15)), Enumerable.Range(51, 15).Concat(part2.Skip(15).Take(6)));

        var score = OfficialExamScoring.Calculate(fixture.Exam, outcomes);

        score.Parts.Single(p => p.Number == 2).Score.ShouldBe(15.60m); // 1.2 x (15 - 6 / 3)
        score.Total.ShouldBe(69.60m);
        score.Passed.ShouldBeTrue();
    }

    [Fact]
    public void Calculate_WhenAPartMinimumIsNotReached_FailsEvenIfTheTotalPasses()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);
        var part2 = Part2Numbers(fixture);
        var outcomes = Outcomes(fixture, Enumerable.Range(1, 50).Concat(part2.Take(10)), Enumerable.Range(51, 15).Concat(part2.Skip(10).Take(6)));

        var score = OfficialExamScoring.Calculate(fixture.Exam, outcomes);

        var secondPart = score.Parts.Single(p => p.Number == 2);
        secondPart.Score.ShouldBe(9.60m);
        secondPart.Passed.ShouldBeFalse();
        score.Total.ShouldBe(63.60m);
        score.Total.ShouldBeGreaterThan(48m);
        score.Passed.ShouldBeFalse();
    }

    [Fact]
    public void Calculate_AnsweringAnAnnulledQuestionCorrectly_AddsNothing()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        var without = OfficialExamScoring.Calculate(fixture.Exam, Outcomes(fixture, [76], []));
        var with = OfficialExamScoring.Calculate(fixture.Exam, Outcomes(fixture, [76, 77, 82, 155], []));

        with.Total.ShouldBe(without.Total);
        with.Parts.Single(p => p.Number == 2).Correct.ShouldBe(1);
    }

    [Fact]
    public void Calculate_AnsweringTheReservesThatReplaceAnnulledQuestions_CountsThem()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        var score = OfficialExamScoring.Calculate(fixture.Exam, Outcomes(fixture, [156, 157], []));

        score.Parts.Single(p => p.Number == 2).Correct.ShouldBe(2);
        score.Parts.Single(p => p.Number == 2).Score.ShouldBe(2.40m);
    }

    [Fact]
    public void Calculate_AnsweringAnUnusedReserve_AddsNothingAndSubtractsNothing()
    {
        var fixture = OfficialExamFixture.Create();

        var score = OfficialExamScoring.Calculate(fixture.Exam, Outcomes(fixture, [151], [152, 155]));

        score.Total.ShouldBe(0m);
        score.Parts.Sum(p => p.Incorrect).ShouldBe(0);
        score.Parts.Sum(p => p.Correct).ShouldBe(0);
    }

    [Fact]
    public void Calculate_WithMoreWrongThanCorrect_NeverGoesBelowZero()
    {
        var fixture = OfficialExamFixture.Create();

        var score = OfficialExamScoring.Calculate(fixture.Exam, Outcomes(fixture, [1], Enumerable.Range(2, 30)));

        score.Parts.Single(p => p.Number == 1).Score.ShouldBe(0m);
        score.Total.ShouldBe(0m);
    }

    [Fact]
    public void Calculate_WithZeroPenaltyDivisor_DoesNotSubtractWrongAnswers()
    {
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", 4, 4m, null, 0)], passScore: 2m);
        var questions = Enumerable.Range(1, 4).Select(n => OfficialExamTests.Data(n, 1)).ToList();
        exam.SetQuestions(questions);

        var score = OfficialExamScoring.Calculate(exam, new Dictionary<Guid, bool>
        {
            [questions[0].QuestionId] = true,
            [questions[1].QuestionId] = true,
            [questions[2].QuestionId] = false,
            [questions[3].QuestionId] = false,
        });

        score.Total.ShouldBe(2m);
        score.Passed.ShouldBeTrue();
    }

    [Fact]
    public void Calculate_WithAnAnnulledQuestionAndNoReserve_AdaptsTheValueOfEachAnswer()
    {
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", 25, 30m, null, 3)], passScore: 1m);
        var questions = Enumerable.Range(1, 25).Select(n => OfficialExamTests.Data(n, 1, annulled: n == 1)).ToList();
        exam.SetQuestions(questions);

        var score = OfficialExamScoring.Calculate(exam, questions.Skip(1).Take(2).ToDictionary(q => q.QuestionId, _ => true));

        score.Parts.Single().EvaluableCount.ShouldBe(24);
        score.Parts.Single().ValuePerCorrect.ShouldBe(1.25m); // 30 / 24
        score.Total.ShouldBe(2.50m);
    }

    [Fact]
    public void Calculate_RoundsEachPartAwayFromZeroToTwoDecimals()
    {
        // 10 / 3 = 3.333... per answer: 1 correct => 3.33 and 2 correct => 6.67.
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", 3, 10m, null, 3)], passScore: 1m);
        var questions = Enumerable.Range(1, 3).Select(n => OfficialExamTests.Data(n, 1)).ToList();
        exam.SetQuestions(questions);

        OfficialExamScoring.Calculate(exam, questions.Take(1).ToDictionary(q => q.QuestionId, _ => true)).Total.ShouldBe(3.33m);
        OfficialExamScoring.Calculate(exam, questions.Take(2).ToDictionary(q => q.QuestionId, _ => true)).Total.ShouldBe(6.67m);
    }

    [Fact]
    public void Calculate_WithoutAnswers_ScoresZeroAndFails()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        var score = OfficialExamScoring.Calculate(fixture.Exam, new Dictionary<Guid, bool>());

        score.Total.ShouldBe(0m);
        score.Passed.ShouldBeFalse();
        score.Parts.Sum(p => p.Blank).ShouldBe(100);
    }

    [Fact]
    public void Calculate_WithAPartWithoutMinimum_PassesItWhateverItsScore()
    {
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", 2, 2m, null, 3)], passScore: 1m);
        var questions = Enumerable.Range(1, 2).Select(n => OfficialExamTests.Data(n, 1)).ToList();
        exam.SetQuestions(questions);

        var score = OfficialExamScoring.Calculate(exam, questions.ToDictionary(q => q.QuestionId, _ => true));

        score.Parts.Single().PassScore.ShouldBeNull();
        score.Parts.Single().Passed.ShouldBeTrue();
        score.Passed.ShouldBeTrue();
    }
}