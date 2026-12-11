using OpoStudy.Contracts.Stats;
using OpoStudy.Mobile.Core.Stats;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class StatsTextsTests
{
    [Theory]
    [InlineData(18, 25, "72 %")]
    [InlineData(1, 8, "13 %")] // 12.5 rounds away from zero
    [InlineData(1, 3, "33 %")]
    [InlineData(2, 3, "67 %")]
    [InlineData(0, 5, "0 %")]
    [InlineData(5, 5, "100 %")]
    public void Percent_Answers_RoundsAwayFromZero(int correct, int answered, string expected) =>
        StatsTexts.Percent(correct, answered).ShouldBe(expected);

    [Fact]
    public void Percent_NoAnswers_IsDash() => StatsTexts.Percent(0, 0).ShouldBe("—");

    [Theory]
    [InlineData(5, 12, "5 de 12")]
    [InlineData(0, 0, "0 de 0")]
    public void TopicsPracticed_Counts_AreJoined(int practiced, int available, string expected) =>
        StatsTexts.TopicsPracticed(practiced, available).ShouldBe(expected);

    [Fact]
    public void TopicScore_Answers_ShowsPercentAndCounts() => StatsTexts.TopicScore(18, 25).ShouldBe("72 % · 18 de 25");

    [Fact]
    public void LastPractice_UtcInstant_ShownInTheGivenZone()
    {
        // 23:30 UTC on 12 November is already the 13th in Madrid (UTC+1).
        var at = new DateTimeOffset(2026, 11, 12, 23, 30, 0, TimeSpan.Zero);
        var madrid = TimeZoneInfo.CreateCustomTimeZone("Madrid", TimeSpan.FromHours(1), "Madrid", "Madrid");

        StatsTexts.LastPractice(at, TimeZoneInfo.Utc).ShouldBe("Última práctica: 12 nov 2026");
        StatsTexts.LastPractice(at, madrid).ShouldBe("Última práctica: 13 nov 2026");
    }

    [Theory]
    [InlineData(2026, 1, 5, "5 ene 2026")]
    [InlineData(2026, 9, 30, "30 sep 2026")]
    [InlineData(2026, 12, 1, "1 dic 2026")]
    public void ShortDate_Date_UsesSpanishAbbreviation(int year, int month, int day, string expected) =>
        StatsTexts.ShortDate(new DateOnly(year, month, day)).ShouldBe(expected);

    [Fact]
    public void LongDate_Date_HasCapitalizedWeekday() =>
        StatsTexts.LongDate(new DateOnly(2026, 11, 24)).ShouldBe("Martes 24 de noviembre");

    [Fact]
    public void MonthTitle_Month_IsCapitalized() => StatsTexts.MonthTitle(new DateOnly(2026, 11, 1)).ShouldBe("Noviembre de 2026");

    [Fact]
    public void DayMonth_Date_HasNoLeadingZeros() => StatsTexts.DayMonth(new DateOnly(2026, 3, 5)).ShouldBe("5/3");

    [Fact]
    public void ShowAllTopics_Count_IsInParentheses() => StatsTexts.ShowAllTopics(12).ShouldBe("Ver todos los temas (12)");

    [Theory]
    [InlineData(1, "1 intento")]
    [InlineData(2, "2 intentos")]
    public void Attempts_Count_UsesSingularOrPlural(int count, string expected) => StatsTexts.Attempts(count).ShouldBe(expected);

    [Theory]
    [InlineData(3, 74.5, "3 correcciones · media 74,5 %")]
    [InlineData(1, 80.0, "1 corrección · media 80 %")]
    [InlineData(2, 66.7, "2 correcciones · media 66,7 %")]
    public void GradingsSummary_Stats_UsesDecimalComma(int completed, double average, string expected) =>
        StatsTexts.GradingsSummary(Grading(completed, (decimal)average)).ShouldBe(expected);

    [Fact]
    public void GradingsSummary_NoGradings_OmitsTheAverage() =>
        StatsTexts.GradingsSummary(Grading(0, null)).ShouldBe("0 correcciones");

    [Theory]
    [InlineData(18.5, 25, 74.0, "18,5 / 25 · 74 %")]
    [InlineData(25, 25, 100.0, "25 / 25 · 100 %")]
    [InlineData(10, 30, 33.3, "10 / 30 · 33 %")]
    [InlineData(1, 8, 12.5, "1 / 8 · 13 %")]
    public void BestScore_Case_ShowsPointsAndWholePercent(double score, int max, double percent, string expected)
    {
        var best = new CaseBestScoreResponse(Guid.NewGuid(), "Caso", null, 2, Guid.NewGuid(), (decimal)score, max, (decimal)percent);

        StatsTexts.BestScore(best).ShouldBe(expected);
    }

    [Fact]
    public void ScoreBarItem_Score_HasFractionPercentAndDay()
    {
        var score = new CaseScoreResponse(Guid.NewGuid(), "Caso 1", new DateTimeOffset(2026, 11, 12, 10, 0, 0, TimeSpan.Zero), 18.5m, 25, 74m);

        var bar = new ScoreBarItem(score, TimeZoneInfo.Utc);

        bar.Fraction.ShouldBe(0.74);
        bar.PercentText.ShouldBe("74 %");
        bar.DateText.ShouldBe("12/11");
        bar.AccessibilityText.ShouldBe("Caso 1, 12/11: 74 %");
    }

    [Fact]
    public void TopicStatItem_Topic_ExposesProgressAndTexts()
    {
        var topic = new TopicStatsResponse(Guid.NewGuid(), 3, "Tema 3. La Constitución", "Bloque I", 25, 18, new DateTimeOffset(2026, 11, 12, 10, 0, 0, TimeSpan.Zero), 0);

        var item = new TopicStatItem(topic, TimeZoneInfo.Utc);

        item.Progress.ShouldBe(0.72);
        item.ScoreText.ShouldBe("72 % · 18 de 25");
        item.LastPracticeText.ShouldBe("Última práctica: 12 nov 2026");
        item.SummaryText.ShouldBe("72 % · 18 de 25 · Última práctica: 12 nov 2026");
        item.HasSection.ShouldBeTrue();
        item.HasQuestions.ShouldBeFalse();
    }

    [Theory]
    [InlineData("SQL", "SQL · 18,5 / 25 · 74 % · 2 intentos")]
    [InlineData(null, "18,5 / 25 · 74 % · 2 intentos")]
    public void BestScoreItem_WithOrWithoutSection_BuildsCompactDetail(string? section, string expected)
    {
        var best = new CaseBestScoreResponse(Guid.NewGuid(), "Caso A", section, 2, Guid.NewGuid(), 18.5m, 25, 74m);

        new BestScoreItem(best).DetailText.ShouldBe(expected);
    }

    private static PracticalCaseStatsResponse Grading(int completed, decimal? average) => new(completed, average, [], []);

    [Theory]
    [InlineData(120, 103, "Cuando estás seguro: 86 % de acierto (120)")]
    [InlineData(0, 0, "Cuando estás seguro: sin datos")]
    public void SureRow_Counts_ShowsPercentOrNoData(int answered, int correct, string expected) =>
        StatsTexts.SureRow(Confidence(sureAnswered: answered, sureCorrect: correct)).ShouldBe(expected);

    [Fact]
    public void UnsureRow_Counts_ShowsPercentAndAnswers() =>
        StatsTexts.UnsureRow(Confidence(unsureAnswered: 35, unsureCorrect: 14)).ShouldBe("Cuando dudas: 40 % de acierto (35)");

    [Theory]
    [InlineData(0.33, 24.8, "Cada fallo resta 0,33 aciertos: arriesgar compensa si aciertas más del 25 %.")]
    [InlineData(0.25, 20, "Cada fallo resta 0,25 aciertos: arriesgar compensa si aciertas más del 20 %.")]
    public void PenaltyLine_WithPenalty_ShowsRoundedBreakEven(double ratio, double breakEven, string expected) =>
        StatsTexts.PenaltyLine((decimal)ratio, (decimal)breakEven).ShouldBe(expected);

    [Fact]
    public void PenaltyLine_NoPenalty_SaysAlwaysAnswer() => StatsTexts.PenaltyLine(0m, 0m).ShouldBe("Los fallos no restan: responde siempre.");

    [Fact]
    public void PenaltyLine_NoRule_IsEmpty() => StatsTexts.PenaltyLine(null, null).ShouldBeEmpty();

    [Theory]
    [InlineData("Answer", 2.1, "Te compensa responder las dudosas: de cada 10, ganas 2,1 aciertos netos.")]
    [InlineData("LeaveBlank", -0.6, "Te compensa dejar en blanco las dudosas: de cada 10 que respondes, pierdes 0,6 aciertos netos.")]
    public void AdviceLine_WithNet_ShowsGainOrLoss(string advice, double net, string expected) =>
        StatsTexts.AdviceLine(Confidence(unsureAnswered: 30, advice: advice, net: (decimal)net)).ShouldBe(expected);

    [Fact]
    public void AdviceLine_NotEnoughData_ShowsHowManyAreMissing() =>
        StatsTexts.AdviceLine(Confidence(unsureAnswered: 7, advice: "NotEnoughData"))
            .ShouldBe("Necesitas al menos 20 respuestas marcadas con «Dudo» para recomendarte algo (llevas 7).");

    [Fact]
    public void AdviceLine_NoPenalty_IsEmpty() => StatsTexts.AdviceLine(Confidence(advice: "NoPenalty", ratio: 0m)).ShouldBeEmpty();

    [Theory]
    [InlineData(0, "0\u00A0s")]
    [InlineData(48, "48\u00A0s")]
    [InlineData(59.4, "59\u00A0s")]
    [InlineData(59.5, "1\u00A0min")]
    [InlineData(60, "1\u00A0min")]
    [InlineData(72, "1\u00A0min 12\u00A0s")]
    [InlineData(130, "2\u00A0min 10\u00A0s")]
    public void Duration_FormatsWholeSeconds(double seconds, string expected) =>
        PaceFormat.Duration((decimal)seconds).ShouldBe(expected);

    [Fact]
    public void PaceAverageLine_ShowsAverageAndCount() =>
        StatsTexts.PaceAverageLine(48m, 320).ShouldBe("Tardas 48\u00A0s por pregunta de media (320 respuestas).");

    [Fact]
    public void PaceAverageLine_OneAnswer_UsesTheSingular() =>
        StatsTexts.PaceAverageLine(72m, 1).ShouldBe("Tardas 1\u00A0min 12\u00A0s por pregunta de media (1 respuesta).");

    [Fact]
    public void PaceExamLine_ShowsTheExamPace() =>
        StatsTexts.PaceExamLine(60m).ShouldBe("En el examen tienes 1\u00A0min por pregunta.");

    [Theory]
    [InlineData(20, 48.0, "Vas bien de tiempo: harías el examen en 80\u00A0min de 100.")]
    [InlineData(20, 60.0, "Vas bien de tiempo: harías el examen en 100\u00A0min de 100.")]
    [InlineData(20, 69.0, "Vas justo de tiempo: necesitarías 115\u00A0min y tienes 100.")]
    public void PaceVerdict_WithEnoughAnswers_SaysIfYouMakeIt(int answers, double average, string expected) =>
        StatsTexts.PaceVerdict(new PaceStatsResponse(answers, (decimal)average, 60m, 100, 100, [])).ShouldBe(expected);

    [Fact]
    public void PaceVerdict_BelowTheMinimum_IsEmpty() =>
        StatsTexts.PaceVerdict(new PaceStatsResponse(19, 48m, 60m, 100, 100, [])).ShouldBeEmpty();

    [Fact]
    public void PaceVerdict_WithoutExamPace_IsEmpty() =>
        StatsTexts.PaceVerdict(new PaceStatsResponse(50, 48m, null, null, null, [])).ShouldBeEmpty();

    [Fact]
    public void PaceWeekLine_WithData_ShowsTheAverage() =>
        StatsTexts.PaceWeekLine(new PaceWeekResponse(new DateOnly(2026, 12, 1), 10, 52m)).ShouldBe("Semana del 1 dic: 52\u00A0s");

    [Fact]
    public void PaceWeekLine_WithoutData_SaysSoWithoutDecimals() =>
        StatsTexts.PaceWeekLine(new PaceWeekResponse(new DateOnly(2026, 11, 24), 0, null)).ShouldBe("Semana del 24 nov: sin datos");

    [Fact]
    public void TopicPace_WithAverage_AddsItAfterASeparator() => StatsTexts.TopicPace(45m).ShouldBe(" · 45\u00A0s por pregunta");

    [Fact]
    public void TopicPace_WithoutAverage_IsEmpty() => StatsTexts.TopicPace(null).ShouldBeEmpty();

    private static ConfidenceStatsResponse Confidence(
        int sureAnswered = 0,
        int sureCorrect = 0,
        int unsureAnswered = 0,
        int unsureCorrect = 0,
        string advice = "NotEnoughData",
        decimal? net = null,
        decimal? ratio = 0.33m) =>
        new(sureAnswered, sureCorrect, unsureAnswered, unsureCorrect, ratio, 24.8m, net, advice);
}