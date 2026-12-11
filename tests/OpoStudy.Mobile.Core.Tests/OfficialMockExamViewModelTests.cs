using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.MockExams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class OfficialMockExamViewModelTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly IExternalLinkOpener _linkOpener = Substitute.For<IExternalLinkOpener>();

    private readonly FakeTimeProvider _time = new(Start);

    private readonly Guid _officialExamId = Guid.NewGuid();

    private readonly Guid _attemptId = Guid.NewGuid();

    private OfficialExamAttemptResponse _attempt = null!;

    private static OfficialExamPartResponse Part(int number, string title, decimal max, decimal min) =>
        new(number, title, 75, max, min, 3);

    private static readonly OfficialExamPartResponse[] Parts =
    [
        Part(1, "Primera parte (teórica)", 90m, 36m),
        Part(2, "Segunda parte (práctica)", 30m, 12m),
    ];

    private static OfficialExamQuestionResponse Question(int order, int number, int part, bool reserve = false, string? caseCode = null) =>
        new(
            Guid.NewGuid(),
            order,
            number,
            part,
            reserve,
            caseCode,
            $"Enunciado {number}",
            [new QuizOptionResponse(Guid.NewGuid(), 0, "Uno"), new QuizOptionResponse(Guid.NewGuid(), 1, "Dos")]);

    private MockExamViewModel CreateSut(int durationMinutes = 180)
    {
        _attempt = new OfficialExamAttemptResponse(
            _attemptId,
            _officialExamId,
            "Examen C1.2003",
            Start,
            Start.AddMinutes(durationMinutes),
            durationMinutes,
            120m,
            48m,
            Parts,
            [new OfficialExamCaseResponse("A", "Supuesto A", "Un funcionario tiene que presentar documentación.")],
            [
                Question(0, 1, 1),
                Question(1, 2, 1),
                Question(2, 151, 1, reserve: true),
                Question(3, 84, 2, caseCode: "A"),
                Question(4, 85, 2, caseCode: "A"),
                Question(5, 155, 2, reserve: true),
            ]);
        _api.StartOfficialExamAsync(_officialExamId, Arg.Any<CancellationToken>()).Returns(_attempt);
        _api.SubmitOfficialExamAsync(_attemptId, Arg.Any<SubmitMockExamRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => new SubmitOfficialExamResponse(BuildResult(call.Arg<SubmitMockExamRequest>()), 7));
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = new MockExamViewModel(_api, _navigation, _dialogs, _announcer, _linkOpener, _time, new FakeAppLifecycle(), NullLogger<MockExamViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.OfficialExamId] = _officialExamId });
        return sut;
    }

    private OfficialExamResultResponse BuildResult(SubmitMockExamRequest request, decimal score = 54m, bool passed = false, bool late = false)
    {
        var selected = request.Answers.ToDictionary(a => a.QuestionId, a => a.OptionId);
        var outcomes = new[] { "Correct", "Incorrect", "UnusedReserve", "Annulled", "Blank", "Correct" };
        var items = _attempt.Questions.Select(q => new OfficialExamResultItem(
            q.QuestionId,
            q.Order,
            q.Number,
            q.Part,
            q.IsReserve,
            q.CaseCode,
            q.Statement,
            q.Options,
            selected.TryGetValue(q.QuestionId, out var id) ? id : null,
            q.Options[0].Id,
            outcomes[q.Order],
            "Porque sí.",
            "Ley 39/2015, art. 1",
            q.Number == 84 ? "Se aprobó una norma nueva en 2026." : null, null, q.Number == 84 ? new DateOnly(2026, 12, 1) : null)).ToList();
        return new OfficialExamResultResponse(
            _attemptId,
            _officialExamId,
            _attempt.Title,
            Start,
            Start.AddMinutes(100),
            late,
            score,
            120m,
            48m,
            passed,
            [
                new OfficialExamPartResultResponse(1, "Primera parte (teórica)", 75, 50, 15, 10, 1.2m, 3, 54m, 90m, 36m, true),
                new OfficialExamPartResultResponse(2, "Segunda parte (práctica)", 24, 10, 6, 8, 1.25m, 3, 9.5m, 30m, 12m, false),
            ],
            _attempt.Cases,
            [new OfficialExamSourceResponse("Cuestionario", "https://example.org/q.pdf"), new OfficialExamSourceResponse("Bases (BOJA)", "https://example.org/boja.pdf")],
            items);
    }

    [Fact]
    public async Task OnAppearingAsync_StartsTheOfficialExamAndKeepsTheOriginalOrderAndNumbers()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        await _api.Received(1).StartOfficialExamAsync(_officialExamId, Arg.Any<CancellationToken>());
        await _api.DidNotReceive().CreateMockExamAsync(Arg.Any<CreateMockExamRequest>(), Arg.Any<CancellationToken>());
        sut.IsOfficial.ShouldBeTrue();
        sut.IsRunning.ShouldBeTrue();
        sut.Title.ShouldBe("Examen C1.2003");
        sut.RemainingText.ShouldBe("180:00");
        sut.Questions.Select(q => q.NumberText).ShouldBe(["1", "2", "151", "84", "85", "155"]);
        sut.PositionText.ShouldBe("Posición 1 de 6");
        sut.AnsweredText.ShouldBe("0 de 6 respondidas");
    }

    [Fact]
    public async Task OnAppearingAsync_WithoutOfficialExamId_ShowsErrorAndCallsNoApi()
    {
        var sut = CreateSut();
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.OfficialExamId] = Guid.Empty });

        await sut.OnAppearingAsync();

        sut.LoadFailed.ShouldBeTrue();
        await _api.DidNotReceive().StartOfficialExamAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Questions_HeaderShowsTheNumberAndReserve()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.CurrentQuestion!.Header.ShouldBe("Pregunta 1");
        sut.Questions[2].Header.ShouldBe("Pregunta 151 · Reserva");
        sut.Questions[2].HeaderDescription.ShouldBe("Pregunta 151, de reserva");
    }

    [Fact]
    public async Task Questions_PartTitleOnlyWhereThePartBegins()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.Questions.Select(q => q.PartTitle).ShouldBe(["Primera parte (teórica)", null, null, "Segunda parte (práctica)", null, null]);
    }

    [Fact]
    public async Task IndexGroups_OneGroupPerPartWithOriginalNumbers()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.IndexGroups.Select(g => g.Title).ShouldBe(["Primera parte (teórica)", "Segunda parte (práctica)"]);
        sut.IndexGroups[0].Questions.Select(q => q.NumberText).ShouldBe(["1", "2", "151"]);
        sut.IndexGroups[1].Questions.Select(q => q.NumberText).ShouldBe(["84", "85", "155"]);
        sut.Questions[2].IndexDescription.ShouldBe("Pregunta 151, de reserva, en blanco");
    }

    [Fact]
    public async Task Case_OpensTheFirstTimeAQuestionOfTheCaseIsShown()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        var block = sut.Questions[3].Case!;
        sut.Questions[0].Case.ShouldBeNull();
        block.IsExpanded.ShouldBeFalse();

        sut.GoToQuestionCommand.Execute(sut.Questions[3]);

        block.IsExpanded.ShouldBeTrue();
        block.Title.ShouldBe("Supuesto A");
        block.Statement.ShouldBe("Un funcionario tiene que presentar documentación.");
        block.StateText.ShouldBe("Supuesto A, desplegado");
        sut.Questions[4].Case.ShouldBeSameAs(block);
    }

    [Fact]
    public async Task Case_CollapsedByTheUser_StaysCollapsedWhenReturning()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        var block = sut.Questions[3].Case!;
        sut.GoToQuestionCommand.Execute(sut.Questions[3]);
        block.ToggleCommand.Execute(null);

        sut.GoToQuestionCommand.Execute(sut.Questions[0]);
        sut.GoToQuestionCommand.Execute(sut.Questions[4]);

        block.IsExpanded.ShouldBeFalse();
        block.StateText.ShouldBe("Supuesto A, plegado");
    }

    [Fact]
    public async Task Select_UpdatesTheAnsweredText()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.SelectOptionCommand.Execute(sut.Questions[0].Options[0]);

        sut.AnsweredText.ShouldBe("1 de 6 respondida");
        sut.AnsweredProgress.ShouldBe(1d / 6);
    }

    [Fact]
    public async Task Submit_SendsTheAnswersWithTheOfficialEndpointAndShowsTheResultByParts()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.SelectOptionCommand.Execute(sut.Questions[0].Options[0]);
        sut.GoToQuestionCommand.Execute(sut.Questions[1]);
        sut.SelectOptionCommand.Execute(sut.Questions[1].Options[1]);

        await sut.SubmitCommand.ExecuteAsync(null);

        await _api.Received(1).SubmitOfficialExamAsync(
            _attemptId,
            Arg.Is<SubmitMockExamRequest>(r => r.Answers.Count == 2),
            Arg.Any<CancellationToken>());
        await _api.DidNotReceive().SubmitMockExamAsync(Arg.Any<Guid>(), Arg.Any<SubmitMockExamRequest>(), Arg.Any<CancellationToken>());
        sut.IsFinished.ShouldBeTrue();
        sut.ScoreText.ShouldBe("54,00 / 120");
        sut.PassedText.ShouldBe("No apto");
        sut.PassScoreText.ShouldBe("Para aprobar: 48 y el mínimo de cada parte");
        sut.NotPassedReason.ShouldBe("No llegas al mínimo de la segunda parte (12)");
        sut.XpText.ShouldBe("+7 XP");
        sut.TimeText.ShouldBe("Tiempo: 100:00 de 180:00");
        sut.PartLines.Count.ShouldBe(2);
        sut.PartLines[0].Summary.ShouldBe("Primera parte (teórica): 54,00 / 90 (mínimo 36) · 50 aciertos · 15 fallos · 10 en blanco");
        sut.PartLines[0].Calculation.ShouldBe("1,2 × (50 − 15 / 3) = 54,00");
        sut.PartLines[0].MinimumText.ShouldBe("Mínimo superado");
        sut.PartLines[1].Calculation.ShouldBe("1,25 × (10 − 6 / 3) = 9,50");
        sut.PartLines[1].MinimumText.ShouldBe("Por debajo del mínimo");
    }

    [Fact]
    public async Task Submit_Result_ShowsOutcomesAsTextAndTheOutdatedNote()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        sut.SelectOptionCommand.Execute(sut.Questions[0].Options[0]);

        await sut.SubmitCommand.ExecuteAsync(null);

        sut.ResultLines.Select(l => l.OutcomeText).ShouldBe(
            ["Acertada", "Fallada", "Reserva no usada · no cuenta", "Anulada · no cuenta", "En blanco", "Acertada"]);
        sut.ResultLines.Select(l => l.Number).ShouldBe([1, 2, 151, 84, 85, 155]);
        sut.ResultLines[2].MetaText.ShouldBe("Reserva");
        sut.ResultLines[3].MetaText.ShouldBe("Supuesto A");
        sut.ResultLines[3].HasOutdatedText.ShouldBeTrue();
        sut.ResultLines[3].OutdatedText.ShouldBe("La norma ha cambiado desde este examen. Se aprobó una norma nueva en 2026.");
        sut.ResultLines[3].AccessibilityText.ShouldContain("Aviso: La norma ha cambiado");
        sut.ResultLines[3].HasSourceChangeNotice.ShouldBeTrue();
        sut.ResultLines[3].AccessibilityText.ShouldContain("Aviso: Esta norma se modificó el 01/12/2026");
        sut.ResultLines[0].HasSourceChangeNotice.ShouldBeFalse();
        sut.ResultLines[0].HasOutdatedText.ShouldBeFalse();
        sut.ResultLines[3].ShowDetails.ShouldBeTrue();
    }

    [Fact]
    public async Task Submit_PassedWithoutAWeakPart_HasNoNotPassedReason()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _api.SubmitOfficialExamAsync(_attemptId, Arg.Any<SubmitMockExamRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var result = BuildResult(call.Arg<SubmitMockExamRequest>(), 69.6m, passed: true);
                return new SubmitOfficialExamResponse(
                    result with { Parts = [.. result.Parts.Select(p => p with { Passed = true })] },
                    0);
            });

        await sut.SubmitCommand.ExecuteAsync(null);

        sut.PassedText.ShouldBe("Apto");
        sut.ScoreText.ShouldBe("69,60 / 120");
        sut.HasNotPassedReason.ShouldBeFalse();
        sut.HasXpText.ShouldBeFalse();
    }

    [Fact]
    public async Task Submit_Result_ListsTheSources()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.SubmitCommand.ExecuteAsync(null);

        sut.HasSources.ShouldBeTrue();
        sut.Sources.Select(s => s.Label).ShouldBe(["Cuestionario", "Bases (BOJA)"]);
    }

    [Fact]
    public async Task OpenSource_OpensTheLinkInTheBrowser()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        await sut.SubmitCommand.ExecuteAsync(null);

        await sut.OpenSourceCommand.ExecuteAsync(sut.Sources[0]);

        await _linkOpener.Received(1).OpenAsync(new Uri("https://example.org/q.pdf"));
    }

    [Fact]
    public async Task OpenSource_WithANonHttpsUrl_DoesNotOpenIt()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.OpenSourceCommand.ExecuteAsync(new ExamSourceLink("Malo", "http://example.org/x"));

        await _linkOpener.DidNotReceiveWithAnyArgs().OpenAsync(default!);
        sut.HasError.ShouldBeTrue();
    }

    [Fact]
    public async Task OpenSource_WhenTheBrowserFails_ShowsAnError()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _linkOpener.OpenAsync(Arg.Any<Uri>()).ThrowsAsync(new InvalidOperationException("no browser"));

        await sut.OpenSourceCommand.ExecuteAsync(new ExamSourceLink("Cuestionario", "https://example.org/q.pdf"));

        sut.ErrorMessage.ShouldBe(OfficialExamTexts.SourceOpenFailed);
    }

    [Fact]
    public async Task Submit_AlreadySubmitted409_ReadsTheOfficialResult()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _api.SubmitOfficialExamAsync(_attemptId, Arg.Any<SubmitMockExamRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiException.Create(
                new HttpRequestMessage(HttpMethod.Post, "http://x/"),
                HttpMethod.Post,
                new HttpResponseMessage(HttpStatusCode.Conflict),
                new RefitSettings()));
        _api.GetOfficialExamResultAsync(_attemptId, Arg.Any<CancellationToken>()).Returns(BuildResult(new SubmitMockExamRequest([])));

        await sut.SubmitCommand.ExecuteAsync(null);

        sut.IsFinished.ShouldBeTrue();
        sut.XpText.ShouldBeEmpty();
    }

    [Fact]
    public async Task Timer_WhenTheTimeIsUp_SubmitsAutomaticallyWithTheOfficialEndpoint()
    {
        var sut = CreateSut(durationMinutes: 180);
        await sut.OnAppearingAsync();
        sut.SelectOptionCommand.Execute(sut.Questions[0].Options[0]);

        _time.Advance(TimeSpan.FromMinutes(180));

        await _api.Received(1).SubmitOfficialExamAsync(
            _attemptId,
            Arg.Is<SubmitMockExamRequest>(r => r.Answers.Count == 1),
            Arg.Any<CancellationToken>());
        sut.IsFinished.ShouldBeTrue();
        _announcer.Received().Announce("Tiempo agotado. Entregando el examen.");
    }

    [Fact]
    public async Task Exit_WhileRunning_AsksFirstAndLeavesWhenConfirmed()
    {
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.ExitCommand.ExecuteAsync(null);

        await _dialogs.Received(1).ConfirmAsync("¿Salir del examen?", Arg.Any<string>(), "Salir", "Seguir");
        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public void OfficialExamTexts_Formats_UseSpanishNumbers()
    {
        OfficialExamTexts.Score(9.5m).ShouldBe("9,50");
        OfficialExamTexts.ScoreLine(69.6m, 120m).ShouldBe("69,60 / 120");
        OfficialExamTexts.Value(1.2m).ShouldBe("1,2");
        OfficialExamTexts.LongDate(new DateOnly(2025, 2, 22)).ShouldBe("22 de febrero de 2025");
    }

    [Fact]
    public void PartCalculation_WithoutPenalty_OmitsTheSubtraction()
    {
        var part = new OfficialExamPartResultResponse(1, "Parte", 50, 40, 5, 5, 1.2m, 0, 48m, 60m, null, true);

        OfficialExamTexts.PartCalculation(part).ShouldBe("1,2 × 40 = 48,00");
        OfficialExamTexts.PartMinimumState(part).ShouldBeNull();
    }
}
