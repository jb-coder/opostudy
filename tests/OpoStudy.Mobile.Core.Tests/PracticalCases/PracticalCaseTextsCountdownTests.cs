using OpoStudy.Mobile.Core.PracticalCases;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

public sealed class PracticalCaseTextsCountdownTests
{
    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(59, "00:59")]
    [InlineData(2520, "42:00")]
    [InlineData(3599, "59:59")]
    [InlineData(3600, "1:00:00")]
    [InlineData(5400, "1:30:00")]
    public void ClockText_WithTimeLeft_FormatsMinutesAndHours(int seconds, string expected) =>
        PracticalCaseTexts.ClockText(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Theory]
    [InlineData(-1, "+00:01")]
    [InlineData(-754, "+12:34")]
    [InlineData(-3725, "+1:02:05")]
    public void ClockText_Overtime_ShowsAPlusSign(int seconds, string expected) =>
        PracticalCaseTexts.ClockText(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Fact]
    public void ClockText_FractionOfASecondLeft_RoundsUp() =>
        PracticalCaseTexts.ClockText(TimeSpan.FromMilliseconds(500)).ShouldBe("00:01");

    [Theory]
    [InlineData(2520, "Quedan 42\u00A0minutos")]
    [InlineData(2461, "Quedan 42\u00A0minutos")]
    [InlineData(60, "Queda 1\u00A0minuto")]
    [InlineData(10, "Queda 1\u00A0minuto")]
    public void ClockDescription_WithTimeLeft_ChangesByMinute(int seconds, string expected) =>
        PracticalCaseTexts.ClockDescription(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Theory]
    [InlineData(-10, "Se acabó el tiempo")]
    [InlineData(-60, "Llevas 1\u00A0minuto de más")]
    [InlineData(-185, "Llevas 3\u00A0minutos de más")]
    public void ClockDescription_Overtime_SaysHowManyMinutesOver(int seconds, string expected) =>
        PracticalCaseTexts.ClockDescription(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Fact]
    public void CountdownLabel_ShowsTheDuration() =>
        PracticalCaseTexts.CountdownLabel(90).ShouldBe("Cuenta atrás de 90\u00A0min");

    [Theory]
    [InlineData(0, "menos de 1\u00A0min")]
    [InlineData(59, "menos de 1\u00A0min")]
    [InlineData(60, "1\u00A0min")]
    [InlineData(2880, "48\u00A0min")]
    [InlineData(4320, "1\u00A0h 12\u00A0min")]
    [InlineData(7200, "2\u00A0h")]
    public void Duration_RoundsDownToMinutes(int seconds, string expected) =>
        PracticalCaseTexts.Duration(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

    [Theory]
    [InlineData(4320, 90, "Tiempo empleado: 1\u00A0h 12\u00A0min de 90\u00A0min")]
    [InlineData(5520, 90, "Tiempo empleado: 1\u00A0h 32\u00A0min de 90\u00A0min (2\u00A0min de más)")]
    [InlineData(7020, 90, "Tiempo empleado: 1\u00A0h 57\u00A0min de 90\u00A0min (27\u00A0min de más)")]
    [InlineData(5430, 90, "Tiempo empleado: 1\u00A0h 30\u00A0min de 90\u00A0min")]
    [InlineData(30, 90, "Tiempo empleado: menos de 1\u00A0min de 90\u00A0min")]
    [InlineData(4320, 0, "Tiempo empleado: 1\u00A0h 12\u00A0min")]
    [InlineData(20, 0, "Tiempo empleado: menos de 1\u00A0min")]
    public void TimeSpentLine_ComparesWithTheEstimatedTime(int seconds, int estimated, string expected) =>
        PracticalCaseTexts.TimeSpentLine(TimeSpan.FromSeconds(seconds), estimated).ShouldBe(expected);
}
