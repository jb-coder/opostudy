using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class OfficialExamTests
{
    internal static OfficialExamQuestionData Data(int number, int part, bool reserve = false, bool annulled = false, string? caseCode = null) =>
        new(Guid.CreateVersion7(), number, part, reserve, annulled, caseCode, null);

    private static OfficialExam OnePartExam(int ordinaryCount = 1) =>
        OfficialExamFixture.NewExam(parts: [new(1, "Uno", ordinaryCount, ordinaryCount, null, 3)], passScore: 1m);

    [Fact]
    public void Create_WithValidData_CreatesActiveExamWithMaxScoreOfTheParts()
    {
        var exam = OfficialExamFixture.NewExam();

        exam.IsActive.ShouldBeTrue();
        exam.MaxScore.ShouldBe(120m);
        exam.Parts.Count.ShouldBe(2);
        exam.Questions.ShouldBeEmpty();
        exam.HeldOn.ShouldBe(new DateOnly(2025, 2, 22));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bad Slug")]
    public void Create_WithInvalidSlug_ThrowsDomainRule(string slug)
    {
        var ex = Should.Throw<DomainRuleException>(() => OfficialExamFixture.NewExam(slug: slug));

        ex.Code.ShouldBe("official_exam.invalid_slug");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(241)]
    public void Create_WithInvalidDuration_ThrowsDomainRule(int minutes)
    {
        var ex = Should.Throw<DomainRuleException>(() => OfficialExamFixture.NewExam(durationMinutes: minutes));

        ex.Code.ShouldBe("official_exam.invalid_duration");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("120.01")]
    [InlineData("48.005")]
    public void Create_WithInvalidPassScore_ThrowsDomainRule(string passScore)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(passScore: decimal.Parse(passScore, System.Globalization.CultureInfo.InvariantCulture)));

        ex.Code.ShouldBe("official_exam.invalid_pass_score");
    }

    [Fact]
    public void Create_WithPassScoreEqualToTheMax_IsAccepted()
    {
        OfficialExamFixture.NewExam(passScore: 120m).PassScore.ShouldBe(120m);
    }

    [Fact]
    public void Create_WithoutSources_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() => OfficialExamFixture.NewExam(sources: []));

        ex.Code.ShouldBe("official_exam.invalid_sources");
    }

    [Theory]
    [InlineData("http://example.org/a.pdf")]
    [InlineData("ftp://example.org/a.pdf")]
    [InlineData("https://")]
    public void Create_WithNonHttpsSourceUrl_ThrowsDomainRule(string url)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(sources: [new OfficialExamSource("Cuestionario", url)]));

        ex.Code.ShouldBe("official_exam.invalid_sources");
    }

    [Fact]
    public void Create_WithRepeatedPartNumber_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(parts: [new(1, "Uno", 10, 10m, null, 3), new(1, "Dos", 10, 10m, null, 3)], passScore: 5m));

        ex.Code.ShouldBe("official_exam.invalid_parts");
    }

    [Fact]
    public void Create_WithPartPassScoreAboveItsMax_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(parts: [new(1, "Uno", 10, 10m, 10.5m, 3)], passScore: 5m));

        ex.Code.ShouldBe("official_exam.invalid_parts");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void Create_WithPenaltyDivisorOutOfRange_ThrowsDomainRule(int divisor)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(parts: [new(1, "Uno", 10, 10m, null, divisor)], passScore: 5m));

        ex.Code.ShouldBe("official_exam.invalid_parts");
    }

    [Fact]
    public void Create_WithZeroPenaltyDivisor_IsAccepted()
    {
        var exam = OfficialExamFixture.NewExam(parts: [new(1, "Uno", 10, 10m, null, 0)], passScore: 5m);

        exam.Parts.Single().PenaltyDivisor.ShouldBe(0);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("TOOLONG")]
    [InlineData("")]
    public void Create_WithInvalidCaseCode_ThrowsDomainRule(string code)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(cases: [new OfficialExamCase(code, "Supuesto", "Enunciado")]));

        ex.Code.ShouldBe("official_exam.invalid_cases");
    }

    [Fact]
    public void Create_WithRepeatedCaseCode_ThrowsDomainRule()
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            OfficialExamFixture.NewExam(cases: [new("A", "Uno", "Enunciado"), new("A", "Dos", "Enunciado")]));

        ex.Code.ShouldBe("official_exam.invalid_cases");
    }

    [Fact]
    public void Update_WithInvalidData_LeavesTheExamUntouched()
    {
        var exam = OfficialExamFixture.NewExam();
        var title = exam.Title;

        Should.Throw<DomainRuleException>(() => exam.Update(
            "Nuevo título", "Otra", "Ref", new DateOnly(2026, 1, 1), 0, 48m, exam.Sources, exam.Parts, exam.Cases));

        exam.Title.ShouldBe(title);
        exam.DurationMinutes.ShouldBe(180);
    }

    [Fact]
    public void HasSameDetailsAs_WithEqualAndChangedDetails_ComparesThem()
    {
        var exam = OfficialExamFixture.NewExam();
        var same = OfficialExamFixture.NewExam();
        var other = OfficialExamFixture.NewExam(durationMinutes: 120);

        exam.HasSameDetailsAs(same).ShouldBeTrue();
        exam.HasSameDetailsAs(other).ShouldBeFalse();
    }

    [Fact]
    public void SetQuestions_WithC12003Layout_PlacesAllQuestions()
    {
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        fixture.Exam.Questions.Count.ShouldBe(107);
        fixture.Exam.Questions.Single(q => q.QuestionId == fixture.Id(84)).CaseCode.ShouldBe("A");
        fixture.Exam.Questions.Single(q => q.QuestionId == fixture.Id(26)).OutdatedNote.ShouldBe("La norma ha cambiado.");
    }

    [Fact]
    public void OrderedQuestions_FollowsTheQuestionnaire()
    {
        var fixture = OfficialExamFixture.Create();

        var numbers = fixture.Exam.OrderedQuestions.Select(q => q.Number).ToList();

        numbers.ShouldBe([.. Enumerable.Range(1, 75), 151, 152, 153, 154, .. Enumerable.Range(76, 25), 155, 156, 157]);
    }

    [Fact]
    public void EvaluableQuestionIds_WithoutAnnulments_ExcludesAllReserves()
    {
        var fixture = OfficialExamFixture.Create();

        fixture.Exam.EvaluableQuestionIds(1).Count.ShouldBe(75);
        fixture.Exam.EvaluableQuestionIds(2).Count.ShouldBe(25);
        fixture.Exam.EvaluableQuestionIds(2).ShouldNotContain(fixture.Id(155));
    }

    [Fact]
    public void EvaluableQuestionIds_WithAnnulledOrdinaryAndAnnulledFirstReserve_SkipsToTheNextReserves()
    {
        // The final key of the call: 77 and 82 annulled in part 2, and so is the reserve 155, so 156 and 157 replace them.
        var fixture = OfficialExamFixture.Create(77, 82, 155);

        var evaluable = fixture.Exam.EvaluableQuestionIds(2);

        evaluable.Count.ShouldBe(25);
        evaluable.ShouldNotContain(fixture.Id(77));
        evaluable.ShouldNotContain(fixture.Id(82));
        evaluable.ShouldNotContain(fixture.Id(155));
        evaluable.ShouldContain(fixture.Id(156));
        evaluable.ShouldContain(fixture.Id(157));
    }

    [Fact]
    public void EvaluableQuestionIds_WithMoreAnnulmentsThanReserves_ReturnsFewerQuestions()
    {
        // Part 2 has 3 reserves for 4 annulled ordinary questions.
        var fixture = OfficialExamFixture.Create(76, 77, 78, 79);

        fixture.Exam.EvaluableQuestionIds(2).Count.ShouldBe(21 + 3);
    }

    [Fact]
    public void EvaluableQuestionIds_WithoutPartNumber_CoversEveryPartInQuestionnaireOrder()
    {
        var fixture = OfficialExamFixture.Create(77);

        var all = fixture.Exam.EvaluableQuestionIds();

        all.Count.ShouldBe(75 + 25);
        all.ShouldContain(fixture.Id(155));
        all.ToList().IndexOf(fixture.Id(1)).ShouldBeLessThan(all.ToList().IndexOf(fixture.Id(76)));
    }

    [Fact]
    public void SetQuestions_WithWrongOrdinaryCount_ThrowsDomainRule()
    {
        var exam = OnePartExam(ordinaryCount: 3);

        var ex = Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1), Data(2, 1)]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }

    [Fact]
    public void SetQuestions_WithRepeatedNumber_ThrowsDomainRule()
    {
        var exam = OnePartExam(ordinaryCount: 2);

        var ex = Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1), Data(1, 1)]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }

    [Fact]
    public void SetQuestions_WithUnknownPart_ThrowsDomainRule()
    {
        var exam = OnePartExam();

        var ex = Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1), Data(2, 9)]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }

    [Fact]
    public void SetQuestions_WithUnknownCase_ThrowsDomainRule()
    {
        var exam = OnePartExam();

        var ex = Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1, caseCode: "Z")]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }

    [Fact]
    public void SetQuestions_WithAPartWithoutEvaluableQuestions_ThrowsDomainRule()
    {
        var exam = OnePartExam();

        var ex = Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1, annulled: true)]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }

    [Fact]
    public void SetQuestions_WithFailure_LeavesTheExamUntouched()
    {
        var exam = OnePartExam(ordinaryCount: 2);

        Should.Throw<DomainRuleException>(() => exam.SetQuestions([Data(1, 1)]));

        exam.Questions.ShouldBeEmpty();
    }

    [Fact]
    public void SetQuestions_Twice_ReportsChangeOnlyWhenSomethingChanged()
    {
        var exam = OnePartExam();
        var data = Data(1, 1);

        var first = exam.SetQuestions([data]);
        var second = exam.SetQuestions([data]);
        var third = exam.SetQuestions([data with { OutdatedNote = "Cambió." }]);

        first.ShouldBeTrue();
        second.ShouldBeFalse();
        third.ShouldBeTrue();
        exam.Questions.Single().OutdatedNote.ShouldBe("Cambió.");
    }

    [Fact]
    public void SetQuestions_WithAQuestionRemoved_KeepsItsPlacement()
    {
        var exam = OnePartExam();
        var kept = Data(1, 1);
        exam.SetQuestions([kept, Data(2, 1, reserve: true)]);

        exam.SetQuestions([kept]);

        exam.Questions.Count.ShouldBe(2);
    }

    [Fact]
    public void SetQuestions_WithANumberTakenByAnotherQuestion_ThrowsDomainRule()
    {
        var exam = OnePartExam();
        var retired = Data(2, 1, reserve: true);
        exam.SetQuestions([Data(1, 1), retired]);

        var ex = Should.Throw<DomainRuleException>(() =>
            exam.SetQuestions([Data(1, 1), retired with { QuestionId = Guid.CreateVersion7() }]));

        ex.Code.ShouldBe("official_exam.invalid_questions");
    }
}