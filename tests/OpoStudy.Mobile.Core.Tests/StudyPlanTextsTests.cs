using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.StudyPlans;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class StudyPlanTextsTests
{
    private static StudyPlanResponse Plan(int? suggested, int pending = 40, int dailyGoal = 10) =>
        new(Guid.NewGuid(), new DateOnly(2026, 11, 20), new DateOnly(2026, 12, 20), 30, suggested, dailyGoal, 100, 100 - pending, pending, 60, 40, "Medium", []);

    [Theory]
    [InlineData(30, "Faltan 30 días")]
    [InlineData(2, "Faltan 2 días")]
    [InlineData(1, "El examen es mañana")]
    [InlineData(0, "¡Hoy es el examen! Mucha suerte.")]
    [InlineData(-1, "Tu examen ya pasó. ¿Tienes nueva fecha?")]
    public void Countdown_DaysLeft_ReturnsText(int daysLeft, string expected) =>
        StudyPlanTexts.Countdown(daysLeft).ShouldBe(expected);

    [Fact]
    public void Countdown_NoDate_ReturnsNull() => StudyPlanTexts.Countdown(null).ShouldBeNull();

    [Fact]
    public void Goal_NoSuggestion_ReturnsNull() => StudyPlanTexts.Goal(Plan(null)).ShouldBeNull();

    [Fact]
    public void Goal_AllSeen_ReturnsReviewText() =>
        StudyPlanTexts.Goal(Plan(0, pending: 0)).ShouldBe("Ya has visto todas las preguntas: dedica los días que quedan a repasar las falladas.");

    [Fact]
    public void Goal_WithinCurrentGoal_ReturnsOnlyTheSuggestion() =>
        StudyPlanTexts.Goal(Plan(8, pending: 40, dailyGoal: 10)).ShouldBe("Para ver las 40 preguntas pendientes a tiempo: unas 8 al día.");

    [Fact]
    public void Goal_AboveCurrentGoal_MentionsSettings() =>
        StudyPlanTexts.Goal(Plan(12, pending: 40, dailyGoal: 10)).ShouldBe(
            "Para ver las 40 preguntas pendientes a tiempo: unas 12 al día. Tu objetivo actual es 10: puedes subirlo en Ajustes.");

    [Theory]
    [InlineData("NotStarted", "Sin empezar")]
    [InlineData("Low", "Baja")]
    [InlineData("Medium", "Media")]
    [InlineData("High", "Alta")]
    public void LevelName_Readiness_ReturnsSpanishName(string readiness, string expected) =>
        StudyPlanTexts.LevelName(readiness).ShouldBe(expected);

    [Fact]
    public void Coverage_Plan_ReturnsSummary() =>
        StudyPlanTexts.Coverage(Plan(2, pending: 40)).ShouldBe("Cobertura: 60 % (60 de 100 preguntas vistas)");

    [Fact]
    public void Readiness_Plan_ReturnsPercent() =>
        StudyPlanTexts.Readiness(Plan(2)).ShouldBe("Preparación: 40 %");

    [Theory]
    [InlineData("Tema 3. La Constitución", "Tema 3 · La Constitución")]
    [InlineData("Informática básica", "Tema 3 · Informática básica")]
    public void TopicName_Title_StripsTheLeadingNumber(string title, string expected) =>
        StudyPlanTexts.TopicName(new TopicReadinessResponse(Guid.NewGuid(), 3, title, null, 10, 2, 2, 1, 20, 10, "Low")).ShouldBe(expected);
}
