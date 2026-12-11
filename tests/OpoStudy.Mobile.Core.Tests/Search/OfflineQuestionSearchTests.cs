using NSubstitute;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Search;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Search;

public sealed class OfflineQuestionSearchTests
{
    private static readonly DateTimeOffset At = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly Guid _examId = Guid.NewGuid();
    private readonly IOfflineContentStore _content = Substitute.For<IOfflineContentStore>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly OfflineQuestionSearch _sut;

    public OfflineQuestionSearchTests()
    {
        _notes.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns([]);
        _sut = new OfflineQuestionSearch(_content, _notes);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static OfflineQuestionResponse Question(string statement, string explanation = "", string[]? options = null) =>
        new(
            Guid.NewGuid(),
            statement,
            explanation,
            "Art. 1",
            [.. (options ?? ["Uno", "Dos"]).Select((text, i) => new OfflineOptionResponse(Guid.NewGuid(), i + 1, text, i == 1))],
            null,
            null);

    private static OfflineTopicResponse Topic(int number, params OfflineQuestionResponse[] questions) =>
        new(Guid.NewGuid(), number, $"Tema {number}", null, questions);

    private OfflineContentResponse Content(string version, params OfflineTopicResponse[] topics) =>
        new(_examId, version, new ExamResponse(_examId, "c1", "C1", "Org", "Grupo"), topics);

    private void GivenContent(string version, params OfflineTopicResponse[] topics) =>
        _content.GetAsync(_examId, Arg.Any<CancellationToken>()).Returns(Content(version, topics));

    [Fact]
    public async Task SearchAsync_WordIsPrefixOfAQuestionWord_FindsIt()
    {
        var question = Question("El silencios administrativo produce efectos");
        GivenContent("v1", Topic(1, question, Question("Otra cosa")));

        var result = await _sut.SearchAsync(_examId, "SILENCIO", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_LongerWordThanTheQuestionHas_DoesNotFindIt()
    {
        GivenContent("v1", Topic(1, Question("El silencio administrativo")));

        var result = await _sut.SearchAsync(_examId, "silencios", Ct);

        result!.Results.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchAsync_AccentsAreIgnoredInBothDirections()
    {
        var question = Question("El análisis funcional");
        GivenContent("v1", Topic(1, question));

        (await _sut.SearchAsync(_examId, "analisis", Ct))!.Results.Count.ShouldBe(1);
        (await _sut.SearchAsync(_examId, "ANÁLISIS", Ct))!.Results.Count.ShouldBe(1);
    }

    [Fact]
    public async Task SearchAsync_EveryWordIsRequired()
    {
        var both = Question("Silencio administrativo positivo");
        GivenContent("v1", Topic(1, both, Question("Silencio negativo")));

        var result = await _sut.SearchAsync(_examId, "silencio admin", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(both.Id);
    }

    [Fact]
    public async Task SearchAsync_StopWordsAndShortWords_AreIgnored()
    {
        var question = Question("Silencio administrativo");
        GivenContent("v1", Topic(1, question));

        var result = await _sut.SearchAsync(_examId, "el silencio de la x", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_OneDigitNumber_IsKeptAndMatchesOnlyThatNumber()
    {
        var raid5 = Question("¿Qué nivel de RAID 5 usa paridad distribuida?");
        GivenContent("v1", Topic(1, raid5, Question("El RAID 1 duplica los discos"), Question("RAID 50 combina niveles")));

        var result = await _sut.SearchAsync(_examId, "RAID 5", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(raid5.Id);
    }

    [Fact]
    public async Task SearchAsync_OnlyStopWords_ReturnsNoResults()
    {
        GivenContent("v1", Topic(1, Question("de la el los")));

        var result = await _sut.SearchAsync(_examId, "de la", Ct);

        result!.Results.ShouldBeEmpty();
        result.HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchAsync_MatchInAnOption_FindsTheQuestion()
    {
        var question = Question("Sobre discos", options: ["RAID 0", "RAID 5 con paridad"]);
        GivenContent("v1", Topic(1, question));

        var result = await _sut.SearchAsync(_examId, "paridad", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_MatchInTheExplanation_FindsTheQuestion()
    {
        var question = Question("Enunciado", explanation: "Lo dice el artículo veintiuno");
        GivenContent("v1", Topic(1, question));

        var result = await _sut.SearchAsync(_examId, "articulo", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_MatchInTheLocalNote_FindsTheQuestion()
    {
        var question = Question("Enunciado sin la palabra");
        GivenContent("v1", Topic(1, question));
        _notes.ListAsync(_examId, Arg.Any<CancellationToken>())
            .Returns([new LocalQuestionNote(question.Id, _examId, Guid.NewGuid(), "Tema 1", "Enunciado", "Truco mnemotécnico", At)]);

        var result = await _sut.SearchAsync(_examId, "mnemotecnico", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_Result_CarriesTopicOptionsByOrderAndTheCorrectOne()
    {
        var question = Question("Silencio", explanation: "Porque sí");
        var topic = Topic(4, question);
        GivenContent("v1", topic);

        var result = (await _sut.SearchAsync(_examId, "silencio", Ct))!.Results.Single();

        result.TopicId.ShouldBe(topic.Id);
        result.TopicNumber.ShouldBe(4);
        result.TopicTitle.ShouldBe("Tema 4");
        result.Options.Select(o => o.Text).ShouldBe(["Uno", "Dos"]);
        result.Options.Select(o => o.IsCorrect).ShouldBe([false, true]);
        result.Explanation.ShouldBe("Porque sí");
        result.LegalReference.ShouldBe("Art. 1");
    }

    [Fact]
    public async Task SearchAsync_StatementMatchesRankAboveOtherMatches()
    {
        var inExplanation = Question("Enunciado", explanation: "silencio");
        var inStatement = Question("Silencio administrativo");
        GivenContent("v1", Topic(1, inExplanation), Topic(2, inStatement));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result!.Results.Select(r => r.QuestionId).ShouldBe([inStatement.Id, inExplanation.Id]);
    }

    [Fact]
    public async Task SearchAsync_MoreMatchesThanTheLimit_ReturnsTheFirst50AndHasMore()
    {
        var questions = Enumerable.Range(1, 51).Select(n => Question($"Silencio {n}")).ToArray();
        GivenContent("v1", Topic(1, questions));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result!.Results.Count.ShouldBe(50);
        result.HasMore.ShouldBeTrue();
        result.Results[0].QuestionId.ShouldBe(questions[0].Id);
    }

    [Fact]
    public async Task SearchAsync_ExactlyTheLimit_DoesNotSetHasMore()
    {
        GivenContent("v1", Topic(1, [.. Enumerable.Range(1, 50).Select(n => Question($"Silencio {n}"))]));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result!.Results.Count.ShouldBe(50);
        result.HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchAsync_NoOfflineCopy_ReturnsNull()
    {
        _content.GetAsync(_examId, Arg.Any<CancellationToken>()).Returns((OfflineContentResponse?)null);

        (await _sut.SearchAsync(_examId, "silencio", Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task SearchAsync_SameVersion_ReusesTheIndex()
    {
        var question = Question("Silencio");
        GivenContent("v1", Topic(1, question));
        await _sut.SearchAsync(_examId, "silencio", Ct);
        // Same version, different content: the cached index is still used.
        GivenContent("v1", Topic(1, Question("Otra cosa distinta")));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Fact]
    public async Task SearchAsync_VersionChanges_RebuildsTheIndex()
    {
        GivenContent("v1", Topic(1, Question("Silencio")));
        await _sut.SearchAsync(_examId, "silencio", Ct);
        var fresh = Question("Nuevo silencio");
        GivenContent("v2", Topic(1, fresh));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result!.Results.ShouldHaveSingleItem().QuestionId.ShouldBe(fresh.Id);
    }
}