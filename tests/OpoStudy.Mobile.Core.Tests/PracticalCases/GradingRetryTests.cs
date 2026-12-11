using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.PracticalCases;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

public sealed class GradingRetryTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly FakeDraftStore _drafts = new();

    private readonly IPracticalCaseClockStore _clocks = Substitute.For<IPracticalCaseClockStore>();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 23, 9, 0, 0, TimeSpan.Zero));

    private static GradingResponse Completed(
        decimal score = 18m,
        int? xp = 0,
        PreviousGradingResponse? previous = null,
        IReadOnlyList<GradingAnswerResponse>? answers = null) =>
        new(
            PracticalCaseTestData.GradingId,
            PracticalCaseTestData.CaseId,
            "Supuesto 1",
            "Completed",
            1,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            25,
            score,
            null,
            null,
            answers ??
            [
                new GradingAnswerResponse(1, "B", "segunda", 10, 5m, null, null, null),
                new GradingAnswerResponse(0, "A", "primera", 15, 13m, null, null, null),
            ],
            xp,
            false,
            Previous: previous);

    private static PreviousGradingResponse Before(decimal? score = 14.5m, int maxPoints = 25) =>
        new(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(-1), maxPoints, score);

    private async Task<GradingViewModel> LoadedAsync(GradingResponse grading)
    {
        _api.GetGradingAsync(PracticalCaseTestData.GradingId, Arg.Any<CancellationToken>()).Returns(grading);
        var sut = new GradingViewModel(_api, _navigation, _dialogs, _drafts, _clocks, _time, Substitute.For<IScreenReaderAnnouncer>(), NullLogger<GradingViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.GradingId] = PracticalCaseTestData.GradingId });
        await sut.OnAppearingAsync();
        return sut;
    }

    [Fact]
    public async Task RetryCommand_Completed_SavesDraftDeletesClockAndNavigatesReplacingThePage()
    {
        var sut = await LoadedAsync(Completed());

        sut.RetryCommand.CanExecute(null).ShouldBeTrue();
        await sut.RetryCommand.ExecuteAsync(null);

        _drafts.Drafts[PracticalCaseTestData.CaseId].Answers.ShouldBe(["primera", "segunda"]);
        _clocks.Received(1).Delete(PracticalCaseTestData.CaseId);
        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
        await _navigation.Received(1).GoToAsync(
            "../practical-case",
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.PracticalCaseId] == PracticalCaseTestData.CaseId));
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("Pending")]
    [InlineData("Processing")]
    public async Task RetryCommand_NotCompleted_IsDisabled(string status)
    {
        var sut = await LoadedAsync(PracticalCaseTestData.Grading(status));

        sut.RetryCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task RetryCommand_DifferentDraftWithText_AsksAndKeepsItWhenDeclined()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft(["otra cosa", string.Empty], DateTimeOffset.UtcNow);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);
        var sut = await LoadedAsync(Completed());

        await sut.RetryCommand.ExecuteAsync(null);

        await _dialogs.Received(1).ConfirmAsync(
            PracticalCaseTexts.RetryReplaceTitle,
            "Ya tienes un borrador de este supuesto. ¿Sustituirlo por las respuestas de esta corrección?",
            Arg.Any<string>(),
            Arg.Any<string>());
        _drafts.Drafts[PracticalCaseTestData.CaseId].Answers[0].ShouldBe("otra cosa");
        _clocks.DidNotReceiveWithAnyArgs().Delete(default);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task RetryCommand_DifferentDraftWithText_ReplacesItWhenConfirmed()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft(["otra cosa", string.Empty], DateTimeOffset.UtcNow);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
        var sut = await LoadedAsync(Completed());

        await sut.RetryCommand.ExecuteAsync(null);

        _drafts.Drafts[PracticalCaseTestData.CaseId].Answers.ShouldBe(["primera", "segunda"]);
        await _navigation.Received(1).GoToAsync("../practical-case", Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task RetryCommand_SameDraftModuloWhitespace_DoesNotAsk()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft([" primera\r\n", "segunda "], DateTimeOffset.UtcNow);
        var sut = await LoadedAsync(Completed());

        await sut.RetryCommand.ExecuteAsync(null);

        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
        await _navigation.Received(1).GoToAsync("../practical-case", Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task RepeatCaseCommand_NoDraft_DeletesClockAndOpensEditorWithoutAsking()
    {
        var sut = await LoadedAsync(Completed());

        await sut.RepeatCaseCommand.ExecuteAsync(null);

        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
        _drafts.Drafts.ContainsKey(PracticalCaseTestData.CaseId).ShouldBeFalse();
        _clocks.Received(1).Delete(PracticalCaseTestData.CaseId);
        await _navigation.Received(1).GoToAsync("practical-case", Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task RepeatCaseCommand_DraftWithText_KeepsItWhenDeclined()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft(["reintento sin enviar", string.Empty], DateTimeOffset.UtcNow);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);
        var sut = await LoadedAsync(Completed());

        await sut.RepeatCaseCommand.ExecuteAsync(null);

        await _dialogs.Received(1).ConfirmAsync(PracticalCaseTexts.StartOverTitle, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        _drafts.Drafts[PracticalCaseTestData.CaseId].Answers[0].ShouldBe("reintento sin enviar");
        _clocks.DidNotReceiveWithAnyArgs().Delete(default);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task RepeatCaseCommand_DraftWithText_DiscardsItWhenConfirmed()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft(["reintento sin enviar", string.Empty], DateTimeOffset.UtcNow);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
        var sut = await LoadedAsync(Completed());

        await sut.RepeatCaseCommand.ExecuteAsync(null);

        _drafts.Drafts.ContainsKey(PracticalCaseTestData.CaseId).ShouldBeFalse();
        _clocks.Received(1).Delete(PracticalCaseTestData.CaseId);
        await _navigation.Received(1).GoToAsync("practical-case", Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task RetryCommand_BlankDraft_DoesNotAsk()
    {
        _drafts.Drafts[PracticalCaseTestData.CaseId] = new PracticalCaseDraft([" ", string.Empty], DateTimeOffset.UtcNow);
        var sut = await LoadedAsync(Completed());

        await sut.RetryCommand.ExecuteAsync(null);

        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
        _drafts.Drafts[PracticalCaseTestData.CaseId].Answers.ShouldBe(["primera", "segunda"]);
    }

    [Fact]
    public async Task Apply_WithPrevious_ShowsComparisonLineWithTheDifference()
    {
        var sut = await LoadedAsync(Completed(score: 18m, previous: Before(14.5m)));

        sut.HasComparison.ShouldBeTrue();
        sut.ComparisonText.ShouldBe("Antes: 14,5 / 25 · Ahora: 18 / 25 (+3,5)");
    }

    [Fact]
    public async Task Apply_PreviousWithDifferentMaxPoints_OmitsTheDifference()
    {
        var sut = await LoadedAsync(Completed(score: 18m, previous: Before(14.5m, maxPoints: 20)));

        sut.ComparisonText.ShouldBe("Antes: 14,5 / 20 · Ahora: 18 / 25");
    }

    [Fact]
    public async Task Apply_WithoutPrevious_HasNoComparison()
    {
        var sut = await LoadedAsync(Completed());

        sut.HasComparison.ShouldBeFalse();
        sut.ComparisonText.ShouldBeNull();
    }

    [Fact]
    public async Task Apply_NoXpBecauseNoImprovement_ExplainsWhy()
    {
        var sut = await LoadedAsync(Completed(xp: 0, previous: Before()));

        sut.XpText.ShouldBe("Sin XP por la nota: el XP solo premia superar tu mejor nota en este supuesto");
    }

    [Fact]
    public async Task Apply_XpWithBonusAndPrevious_ShowsTheXpAsUsual()
    {
        var sut = await LoadedAsync(Completed(xp: 55, previous: Before()));

        sut.XpText.ShouldBe("+55 XP");
    }

    [Fact]
    public async Task Apply_PartsAndCriteria_CarryTheirDifferences()
    {
        var sut = await LoadedAsync(Completed(
            previous: Before(),
            answers:
            [
                new GradingAnswerResponse(
                    0,
                    "A",
                    "x",
                    10,
                    8m,
                    null,
                    null,
                    [
                        new CriterionScoreResponse("Sube", 5, 5m, 4m),
                        new CriterionScoreResponse("Baja", 5, 2m, 2.5m),
                        new CriterionScoreResponse("Igual", 5, 1m, 1m),
                        new CriterionScoreResponse("Sin comparar", 5, 1m),
                    ],
                    PreviousScore: 6m),
                new GradingAnswerResponse(1, "B", "y", 10, 3m, null, null, null),
            ]));

        var first = sut.Parts[0];
        first.Change!.Text.ShouldBe("+2");
        first.Change.Description.ShouldBe("sube 2 puntos");
        first.Criteria[0].Change!.Description.ShouldBe("sube 1 punto");
        first.Criteria[1].Change!.Text.ShouldBe("−0,5");
        first.Criteria[1].Change!.Description.ShouldBe("baja 0,5 puntos");
        first.Criteria[2].Change!.Text.ShouldBe("Igual");
        first.Criteria[2].Change!.Description.ShouldBe("igual");
        first.Criteria[3].HasChange.ShouldBeFalse();
        sut.Parts[1].HasChange.ShouldBeFalse();
    }

    [Theory]
    [InlineData(1, "sube 1 punto")]
    [InlineData(0.5, "sube 0,5 puntos")]
    [InlineData(-1, "baja 1 punto")]
    [InlineData(-2.5, "baja 2,5 puntos")]
    [InlineData(0, "igual")]
    public void DifferenceDescription_UsesWordsForTheScreenReader(double difference, string expected) =>
        PracticalCaseTexts.DifferenceDescription((decimal)difference).ShouldBe(expected);
}