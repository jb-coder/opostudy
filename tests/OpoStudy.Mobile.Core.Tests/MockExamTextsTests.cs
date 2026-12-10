using OpoStudy.Mobile.Core.MockExams;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class MockExamTextsTests
{
    [Theory]
    [InlineData(0, "Tiempo agotado")]
    [InlineData(45, "Queda menos de un minuto")]
    [InlineData(60, "Queda 1 minuto")]
    [InlineData(61, "Queda 1 minuto y 1 segundo")]
    [InlineData(72, "Queda 1 minuto y 12 segundos")]
    [InlineData(120, "Quedan 2 minutos")]
    [InlineData(1410, "Quedan 23 minutos y 30 segundos")]
    public void RemainingDescription_GivenRemainingSeconds_ReadsExactTime(int seconds, string expected) =>
        MockExamTexts.RemainingDescription(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Theory]
    [InlineData(1, 1, "Netas: 1 − 1 × 0,5 = 0,5")]
    [InlineData(0, 2, "Netas: 0 − 2 × 0,5 = −1")]
    public void NetCalculation_GivenCounts_UsesMinusSign(int correct, int incorrect, string expected) =>
        MockExamTexts.NetCalculation(correct, incorrect, 0.5m).ShouldBe(expected);

    [Fact]
    public void Position_GivenNumberAndTotal_ReadsPosition() =>
        MockExamTexts.Position(3, 10).ShouldBe("Pregunta 3 de 10");

    [Theory]
    [InlineData(0, "0 de 4 respondidas")]
    [InlineData(1, "1 de 4 respondida")]
    [InlineData(3, "3 de 4 respondidas")]
    public void Answered_GivenCount_UsesSingularOnlyForOne(int answered, string expected) =>
        MockExamTexts.Answered(answered, 4).ShouldBe(expected);

    [Fact]
    public void PaceLine_ShowsYourPaceAndTheExamOne() =>
        MockExamTexts.PaceLine(48.4m, 60m, 100, 100)
            .ShouldBe("Tu ritmo: 48\u00A0s por pregunta. Examen: 1\u00A0min por pregunta (100 preguntas en 100\u00A0min).");

    [Theory]
    [InlineData(48.0, "A este ritmo harías las 100 preguntas en 80\u00A0min: te sobrarían 20\u00A0min.")]
    [InlineData(69.0, "A este ritmo harías las 100 preguntas en 115\u00A0min: te faltarían 15\u00A0min.")]
    [InlineData(60.0, "A este ritmo harías las 100 preguntas en 100\u00A0min: justo a tiempo.")]
    [InlineData(59.4, "A este ritmo harías las 100 preguntas en 99\u00A0min: te sobraría 1\u00A0min.")]
    [InlineData(60.6, "A este ritmo harías las 100 preguntas en 101\u00A0min: te faltaría 1\u00A0min.")]
    public void ProjectionLine_WithEnoughAnswers_ComparesWithTheExamDuration(double average, string expected) =>
        MockExamTexts.ProjectionLine((decimal)average, 20, 100, 100).ShouldBe(expected);

    [Fact]
    public void ProjectionLine_BelowTheMinimumOfTimedAnswers_IsEmpty() =>
        MockExamTexts.ProjectionLine(48m, 19, 100, 100).ShouldBeEmpty();

    [Fact]
    public void SlowestLine_MoreThanThree_ListsTheThreeSlowest() =>
        MockExamTexts.SlowestLine([(7, 90_000), (12, 130_000), (3, 20_000), (40, 115_000)])
            .ShouldBe("Donde más tardaste: pregunta 12 (2\u00A0min 10\u00A0s), 40 (1\u00A0min 55\u00A0s) y 7 (1\u00A0min 30\u00A0s).");

    [Fact]
    public void SlowestLine_Tie_OrdersByQuestionNumber() =>
        MockExamTexts.SlowestLine([(9, 60_000), (2, 60_000), (5, 60_000), (1, 10_000)])
            .ShouldBe("Donde más tardaste: pregunta 2 (1\u00A0min), 5 (1\u00A0min) y 9 (1\u00A0min).");

    [Fact]
    public void SlowestLine_TwoAnswers_JoinsWithY() =>
        MockExamTexts.SlowestLine([(4, 30_000), (8, 45_000)])
            .ShouldBe("Donde más tardaste: pregunta 8 (45\u00A0s) y 4 (30\u00A0s).");

    [Fact]
    public void SlowestLine_OneAnswer_ListsIt() =>
        MockExamTexts.SlowestLine([(4, 30_000)]).ShouldBe("Donde más tardaste: pregunta 4 (30\u00A0s).");

    [Fact]
    public void SlowestLine_NoAnswers_IsEmpty() => MockExamTexts.SlowestLine([]).ShouldBeEmpty();

    [Fact]
    public void QuestionTime_Formats_MinutesAndSeconds() => MockExamTexts.QuestionTime(70_000).ShouldBe("Tiempo: 1\u00A0min 10\u00A0s");
}
