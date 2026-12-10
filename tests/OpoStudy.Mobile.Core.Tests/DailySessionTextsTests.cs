using OpoStudy.Contracts.DailySessions;
using OpoStudy.Mobile.Core.DailySessions;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class DailySessionTextsTests
{
    private static DailySessionResponse Session(int due = 0, int mistakes = 0, int unseen = 0, int practice = 0, bool goalMet = false) =>
        new(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 20),
            due + mistakes + unseen + practice,
            due + mistakes + unseen + practice,
            due,
            mistakes,
            unseen,
            practice,
            10,
            3,
            goalMet,
            []);

    [Theory]
    [InlineData(1, "1 pregunta")]
    [InlineData(28, "28 preguntas")]
    public void QuestionCount_SingularAndPlural_ReturnsText(int count, string expected) =>
        DailySessionTexts.QuestionCount(count).ShouldBe(expected);

    [Fact]
    public void Breakdown_AllCategories_JoinsThemWithMiddleDot() =>
        DailySessionTexts.Breakdown(Session(due: 12, mistakes: 5, unseen: 8, practice: 3))
            .ShouldBe("12 repasos · 5 falladas · 8 nuevas · 3 de refuerzo");

    [Fact]
    public void Breakdown_OneOfEach_UsesTheSingular() =>
        DailySessionTexts.Breakdown(Session(due: 1, mistakes: 1, unseen: 1, practice: 1))
            .ShouldBe("1 repaso · 1 fallada · 1 nueva · 1 de refuerzo");

    [Fact]
    public void Breakdown_ZeroCategories_AreOmitted() =>
        DailySessionTexts.Breakdown(Session(due: 4, unseen: 6)).ShouldBe("4 repasos · 6 nuevas");

    [Fact]
    public void Breakdown_NoQuestions_IsEmpty() =>
        DailySessionTexts.Breakdown(Session()).ShouldBeEmpty();

    [Fact]
    public void Description_AllCategories_IsASentence() =>
        DailySessionTexts.Description(Session(due: 12, mistakes: 5, unseen: 8, practice: 3))
            .ShouldBe("Estudiar hoy: 28 preguntas. 12 repasos, 5 falladas, 8 nuevas y 3 de refuerzo.");

    [Fact]
    public void Description_TwoCategories_JoinsWithAnd() =>
        DailySessionTexts.Description(Session(mistakes: 1, unseen: 9))
            .ShouldBe("Estudiar hoy: 10 preguntas. 1 fallada y 9 nuevas.");

    [Fact]
    public void Description_OneCategory_HasNoConjunction() =>
        DailySessionTexts.Description(Session(unseen: 1))
            .ShouldBe("Estudiar hoy: 1 pregunta. 1 nueva.");

    [Fact]
    public void Description_GoalMet_AddsTheGoalMetLine() =>
        DailySessionTexts.Description(Session(unseen: 5, goalMet: true))
            .ShouldBe("Estudiar hoy: 5 preguntas. 5 nuevas. Objetivo de hoy cumplido. Puedes hacer otra sesión.");

    [Fact]
    public void Texts_AreTheOnesOfTheSpec()
    {
        DailySessionTexts.CardTitle.ShouldBe("Estudiar hoy");
        DailySessionTexts.StartButton.ShouldBe("Empezar");
        DailySessionTexts.GoalMet.ShouldBe("Objetivo de hoy cumplido. Puedes hacer otra sesión.");
    }
}
