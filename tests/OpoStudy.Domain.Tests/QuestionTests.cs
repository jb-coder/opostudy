using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class QuestionTests
{
    private static readonly Guid TopicId = Guid.CreateVersion7();

    internal static AnswerOptionData[] Options(int count = 4, int correct = 0) =>
        [.. Enumerable.Range(0, count).Select(i => new AnswerOptionData($"Option {i}", i == correct))];

    internal static Question NewQuestion(int optionCount = 4, int correct = 0) =>
        Question.Create(TopicId, "test/t01/0001", "Statement?", "Explanation", "CE art. 1", Options(optionCount, correct));

    private const string BoeUrl = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9";

    private static Question NewQuestionWithUrl(string? url) =>
        Question.Create(TopicId, "test/t01/0001", "Statement?", "Explanation", "CE art. 1", Options(), url);

    [Fact]
    public void Create_WithBoeUrl_StoresUrl()
    {
        NewQuestionWithUrl(BoeUrl).SourceUrl.ShouldBe(BoeUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankUrl_StoresNull(string? url)
    {
        NewQuestionWithUrl(url).SourceUrl.ShouldBeNull();
    }

    [Theory]
    [InlineData("http://www.boe.es/buscar/act.php?id=BOE-A-2015-10565")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not a url")]
    [InlineData("https://user:pass@www.boe.es/x")]
    public void Create_WithInvalidUrl_Throws(string url)
    {
        var ex = Should.Throw<DomainRuleException>(() => NewQuestionWithUrl(url));

        ex.Code.ShouldBe("question.invalid_source_url");
    }

    [Theory]
    [InlineData("https://example.com/x")]
    [InlineData("https://www.boe.es.evil.com/x")]
    [InlineData("https://boe.es/x")]
    public void Create_WithDisallowedHost_Throws(string url)
    {
        var ex = Should.Throw<DomainRuleException>(() => NewQuestionWithUrl(url));

        ex.Code.ShouldBe("question.invalid_source_url");
    }

    [Fact]
    public void Create_WithTooLongUrl_Throws()
    {
        var url = "https://www.boe.es/" + new string('a', Limits.SourceUrl);

        var ex = Should.Throw<DomainRuleException>(() => NewQuestionWithUrl(url));

        ex.Code.ShouldBe("question.invalid_source_url");
    }

    [Fact]
    public void Update_WithNewUrl_ReplacesUrl()
    {
        var question = NewQuestionWithUrl(null);

        question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl);

        question.SourceUrl.ShouldBe(BoeUrl);
    }

    [Fact]
    public void Update_WithInvalidUrl_LeavesQuestionUntouched()
    {
        var question = NewQuestionWithUrl(BoeUrl);

        Should.Throw<DomainRuleException>(
            () => question.Update(TopicId, "Other?", "Explanation", "CE art. 1", Options(), "http://www.boe.es/x"));

        question.SourceUrl.ShouldBe(BoeUrl);
        question.Statement.ShouldBe("Statement?");
    }

    private static Question MarkedQuestion(DateOnly changedOn, DateOnly? verifiedOn = null)
    {
        var question = NewQuestionWithUrl(BoeUrl);
        if (verifiedOn is not null)
        {
            question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl, verifiedOn);
        }

        question.MarkSourceChanged(changedOn);
        return question;
    }

    [Fact]
    public void MarkSourceChanged_WithoutMark_SetsDate()
    {
        var question = NewQuestionWithUrl(BoeUrl);

        question.MarkSourceChanged(new DateOnly(2026, 12, 1)).ShouldBeTrue();

        question.SourceChangedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void MarkSourceChanged_WithOlderDate_KeepsNewest()
    {
        var question = MarkedQuestion(new DateOnly(2026, 12, 1));

        question.MarkSourceChanged(new DateOnly(2026, 6, 1)).ShouldBeFalse();
        question.MarkSourceChanged(new DateOnly(2026, 12, 1)).ShouldBeFalse();
        question.MarkSourceChanged(new DateOnly(2026, 12, 5)).ShouldBeTrue();

        question.SourceChangedOn.ShouldBe(new DateOnly(2026, 12, 5));
    }

    [Fact]
    public void MarkSourceChanged_VerifiedAfterChange_DoesNothing()
    {
        var question = NewQuestionWithUrl(BoeUrl);
        question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl, new DateOnly(2026, 12, 3));

        question.MarkSourceChanged(new DateOnly(2026, 12, 3)).ShouldBeFalse();
        question.MarkSourceChanged(new DateOnly(2026, 12, 1)).ShouldBeFalse();

        question.SourceChangedOn.ShouldBeNull();
    }

    [Fact]
    public void Update_WithVerifiedOnAfterChange_ClearsMark()
    {
        var question = MarkedQuestion(new DateOnly(2026, 12, 1));

        question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl, new DateOnly(2026, 12, 1));

        question.SourceChangedOn.ShouldBeNull();
        question.SourceVerifiedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Update_WithVerifiedOnBeforeChange_KeepsMark()
    {
        var question = MarkedQuestion(new DateOnly(2026, 12, 1));

        question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl, new DateOnly(2026, 11, 30));

        question.SourceChangedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Update_WithoutVerifiedOn_KeepsMark()
    {
        var question = MarkedQuestion(new DateOnly(2026, 12, 1));

        question.Update(TopicId, "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl);

        question.SourceChangedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Create_WithVerifiedOn_StoresDate()
    {
        var question = Question.Create(TopicId, "test/t01/0001", "Statement?", "Explanation", "CE art. 1", Options(), BoeUrl, new DateOnly(2026, 12, 1));

        question.SourceVerifiedOn.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Create_WithOneCorrectOption_CreatesOrderedOptions()
    {
        var question = NewQuestion(correct: 2);

        question.IsActive.ShouldBeTrue();
        question.Options.Select(o => o.Order).ShouldBe([0, 1, 2, 3]);
        question.Options.ShouldAllBe(o => o.QuestionId == question.Id);
        question.CorrectOption.Order.ShouldBe(2);
    }

    [Fact]
    public void Create_WithoutCorrectOption_ThrowsDomainRule()
    {
        AnswerOptionData[] options = [new("A", false), new("B", false)];

        var ex = Should.Throw<DomainRuleException>(() => Question.Create(TopicId, "k", "s", "e", "r", options));

        ex.Code.ShouldBe("question.no_correct_option");
    }

    [Fact]
    public void Create_WithTwoCorrectOptions_ThrowsDomainRule()
    {
        AnswerOptionData[] options = [new("A", true), new("B", true), new("C", false)];

        var ex = Should.Throw<DomainRuleException>(() => Question.Create(TopicId, "k", "s", "e", "r", options));

        ex.Code.ShouldBe("question.multiple_correct_options");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Create_WithOptionCountOutOfRange_ThrowsDomainRule(int count)
    {
        var ex = Should.Throw<DomainRuleException>(() => NewQuestion(optionCount: count));

        ex.Code.ShouldBe("question.invalid_option_count");
    }

    [Theory]
    [InlineData("", "e", "r", "question.invalid_statement")]
    [InlineData("s", "  ", "r", "question.invalid_explanation")]
    [InlineData("s", "e", "", "question.invalid_legal_reference")]
    public void Create_WithEmptyText_ThrowsDomainRule(string statement, string explanation, string legalReference, string code)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            Question.Create(TopicId, "k", statement, explanation, legalReference, Options()));

        ex.Code.ShouldBe(code);
    }

    [Fact]
    public void Create_WithTooLongExplanation_ThrowsDomainRule()
    {
        var explanation = new string('x', Limits.Explanation + 1);

        var ex = Should.Throw<DomainRuleException>(() => Question.Create(TopicId, "k", "s", explanation, "r", Options()));

        ex.Code.ShouldBe("question.invalid_explanation");
    }

    [Fact]
    public void Update_WithSameOptionCount_KeepsOptionIdsAndChangesCorrectOne()
    {
        var question = NewQuestion(correct: 0);
        var ids = question.Options.Select(o => o.Id).ToList();

        question.Update(TopicId, "New", "New explanation", "CE art. 2", Options(correct: 3));

        question.Options.Select(o => o.Id).ShouldBe(ids);
        question.CorrectOption.Order.ShouldBe(3);
        question.Statement.ShouldBe("New");
    }

    [Fact]
    public void Update_WithInvalidOptionText_LeavesQuestionUntouched()
    {
        var question = NewQuestion(correct: 0);
        AnswerOptionData[] invalid = [new("New A", false), new("New B", true), new(" ", false), new("New D", false)];

        var ex = Should.Throw<DomainRuleException>(() => question.Update(TopicId, "New", "New explanation", "CE art. 2", invalid));

        ex.Code.ShouldBe("option.invalid_text");
        question.Statement.ShouldBe("Statement?");
        question.Explanation.ShouldBe("Explanation");
        question.LegalReference.ShouldBe("CE art. 1");
        question.Options.Select(o => o.Text).ShouldBe(["Option 0", "Option 1", "Option 2", "Option 3"]);
        question.CorrectOption.Order.ShouldBe(0);
    }

    [Fact]
    public void Update_WithInvalidExplanation_LeavesQuestionUntouched()
    {
        var question = NewQuestion(correct: 0);

        Should.Throw<DomainRuleException>(() => question.Update(TopicId, "New", " ", "CE art. 2", Options(correct: 2)));

        question.Statement.ShouldBe("Statement?");
        question.Options.Select(o => o.Text).ShouldBe(["Option 0", "Option 1", "Option 2", "Option 3"]);
        question.CorrectOption.Order.ShouldBe(0);
    }

    [Fact]
    public void Update_ChangingOptionCount_ThrowsDomainRule()
    {
        var question = NewQuestion(optionCount: 4);

        var ex = Should.Throw<DomainRuleException>(() => question.Update(TopicId, "s", "e", "r", Options(count: 3)));

        ex.Code.ShouldBe("question.option_count_changed");
    }
}