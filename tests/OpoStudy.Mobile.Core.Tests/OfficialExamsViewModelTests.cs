using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.MockExams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class OfficialExamsViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly FakePreferencesStore _preferences = new();

    private readonly OfflineDoubles _offline = new();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly Guid _examId = Guid.NewGuid();

    private static OfficialExamPartResponse Part(int number, string title, int divisor = 3, decimal? passScore = 36m) =>
        new(number, title, 75, 90m, passScore, divisor);

    private static OfficialExamSummaryResponse Summary(
        IReadOnlyList<OfficialExamPartResponse>? parts = null,
        OfficialExamBestAttemptResponse? best = null,
        int reserves = 7) =>
        new(
            Guid.NewGuid(),
            "Ayudantes Técnicos, opción Informática (C1.2003) · Junta de Andalucía",
            "Junta de Andalucía · IAAP",
            "Acceso libre, OEP 2022 y 2023",
            new DateOnly(2025, 2, 22),
            100,
            reserves,
            180,
            120m,
            48m,
            parts ?? [Part(1, "Primera parte (teórica)"), Part(2, "Segunda parte (práctica)", passScore: 12m)],
            [new OfficialExamSourceResponse("Cuestionario", "https://example.org/q.pdf")],
            best,
            best is null ? 0 : 1);

    private MockExamsViewModel CreateSut(IReadOnlyList<OfficialExamSummaryResponse>? official = null)
    {
        _api.GetExercisesAsync(_examId, Arg.Any<CancellationToken>()).Returns(Array.Empty<ExamExerciseResponse>());
        _api.GetOfficialExamsAsync(_examId, Arg.Any<CancellationToken>()).Returns(official ?? []);
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = new MockExamsViewModel(_api, _navigation, _dialogs, _preferences, _offline.State, _announcer, NullLogger<MockExamsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador" });
        return sut;
    }

    [Fact]
    public async Task OnAppearingAsync_WithOfficialExams_ShowsTheCardWithAllTheTexts()
    {
        var best = new OfficialExamBestAttemptResponse(Guid.NewGuid(), 69.6m, true, DateTimeOffset.UtcNow);
        var sut = CreateSut([Summary(best: best)]);

        await sut.OnAppearingAsync();

        var card = sut.OfficialExams.ShouldHaveSingleItem();
        sut.ShowOfficialSection.ShouldBeTrue();
        card.Subtitle.ShouldBe("Junta de Andalucía · IAAP · 22 de febrero de 2025");
        card.Details.ShouldBe("100 preguntas + 7 de reserva · 180 minutos · sobre 120");
        card.PenaltyText.ShouldBe("Cada fallo resta un tercio de un acierto");
        card.PassText.ShouldBe("Para aprobar: 48 y el mínimo de cada parte");
        card.BestAttemptText.ShouldBe("Mejor nota: 69,60 / 120 · Apto");
    }

    [Fact]
    public async Task OnAppearingAsync_WithoutAttempts_SaysNotDoneYet()
    {
        var sut = CreateSut([Summary()]);

        await sut.OnAppearingAsync();

        sut.OfficialExams.Single().BestAttemptText.ShouldBe("Aún no lo has hecho");
    }

    [Fact]
    public async Task OnAppearingAsync_WithoutOfficialExams_HidesTheSection()
    {
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.ShowOfficialSection.ShouldBeFalse();
        sut.HasOfficialError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_WhenOfficialListFails_ShowsTheErrorOnlyInItsSection()
    {
        var sut = CreateSut();
        _api.GetOfficialExamsAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

        await sut.OnAppearingAsync();

        sut.HasOfficialError.ShouldBeTrue();
        sut.ShowOfficialSection.ShouldBeTrue();
        sut.HasError.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_WhenExercisesFail_StillLoadsTheOfficialExams()
    {
        var sut = CreateSut([Summary()]);
        _api.GetExercisesAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

        await sut.OnAppearingAsync();

        sut.HasError.ShouldBeTrue();
        sut.OfficialExams.Count.ShouldBe(1);
        sut.HasOfficialError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_BothListsAreRequestedBeforeEitherCompletes()
    {
        var sut = CreateSut([Summary()]);
        var exercises = new TaskCompletionSource<IReadOnlyList<ExamExerciseResponse>>();
        _api.GetExercisesAsync(_examId, Arg.Any<CancellationToken>()).Returns(exercises.Task);

        var loading = sut.OnAppearingAsync();

        await _api.Received(1).GetOfficialExamsAsync(_examId, Arg.Any<CancellationToken>());
        exercises.SetResult([]);
        await loading;
    }

    [Fact]
    public async Task OnAppearingAsync_Again_ReloadsTheBestAttempt()
    {
        var sut = CreateSut([Summary()]);
        await sut.OnAppearingAsync();
        var best = new OfficialExamBestAttemptResponse(Guid.NewGuid(), 54m, false, DateTimeOffset.UtcNow);
        _api.GetOfficialExamsAsync(_examId, Arg.Any<CancellationToken>()).Returns([Summary(best: best)]);

        await sut.OnAppearingAsync();

        sut.OfficialExams.ShouldHaveSingleItem().BestAttemptText.ShouldBe("Mejor nota: 54,00 / 120 · No apto");
    }

    [Theory]
    [InlineData(3, "Cada fallo resta un tercio de un acierto")]
    [InlineData(2, "Cada fallo resta la mitad de un acierto")]
    [InlineData(4, "Cada fallo resta un cuarto de un acierto")]
    [InlineData(0, "Los fallos no restan")]
    [InlineData(5, "Cada fallo resta 1/5 de un acierto")]
    public void PenaltyLines_SameDivisorInEveryPart_IsOneLine(int divisor, string expected)
    {
        var lines = OfficialExamTexts.PenaltyLines([Part(1, "Uno", divisor), Part(2, "Dos", divisor)]);

        lines.ShouldBe([expected]);
    }

    [Fact]
    public void PenaltyLines_DifferentDivisors_IsOneLinePerPart()
    {
        var lines = OfficialExamTexts.PenaltyLines([Part(1, "Teoría", 3), Part(2, "Práctica", 0)]);

        lines.ShouldBe(["Teoría: cada fallo resta un tercio de un acierto", "Práctica: los fallos no restan"]);
    }

    [Fact]
    public async Task StartOfficial_Confirms_AndNavigatesWithTheOfficialExamId()
    {
        var summary = Summary();
        var sut = CreateSut([summary]);
        await sut.OnAppearingAsync();

        await sut.StartOfficialCommand.ExecuteAsync(sut.OfficialExams.Single());

        await _dialogs.Received(1).ConfirmAsync(
            summary.Title,
            "Tendrás 180 minutos para 100 preguntas y 7 de reserva. Al acabar el tiempo se entrega solo.",
            "Empezar",
            "Cancelar");
        await _navigation.Received(1).GoToAsync(
            Routes.MockExam,
            Arg.Is<IReadOnlyDictionary<string, object>?>(p => p != null && (Guid)p[QueryKeys.OfficialExamId] == summary.Id));
    }

    [Fact]
    public async Task StartOfficial_WhenUserCancels_DoesNotNavigate()
    {
        var sut = CreateSut([Summary()]);
        await sut.OnAppearingAsync();
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await sut.StartOfficialCommand.ExecuteAsync(sut.OfficialExams.Single());

        await _navigation.DidNotReceive().GoToAsync(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object>?>());
    }
}
