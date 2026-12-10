using OpoStudy.Domain.Questions;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class FlashcardEligibilityTests
{
    private const string NormalStatement = "¿Cuál es el plazo para recurrir?";
    private const string NormalAnswer = "Un mes";

    [Theory]
    [InlineData("Todas las anteriores.")]
    [InlineData("NINGUNA ES CORRECTA")]
    [InlineData("Ni A ni B son correctas")]
    [InlineData("Las respuestas a) y c) son correctas")]
    [InlineData("a, b y c")]
    [InlineData("Ambas son correctas")]
    [InlineData("  Ninguna de las anteriores ;")]
    [InlineData("TODAS LAS ANTERIORES SON CORRECTAS")]
    public void IsEligible_AnswerReferringToOtherOptions_ReturnsFalse(string answer) =>
        FlashcardEligibility.IsEligible(NormalStatement, answer).ShouldBeFalse();

    [Theory]
    [InlineData("Todas las normas nacionales anteriores sobre esa materia")]
    [InlineData("Las actividades A y B")]
    [InlineData("a y b son NULL, porque cualquier comparación con NULL da desconocido")]
    [InlineData("Tres años inmediatamente anteriores")]
    public void IsEligible_AnswerSimilarToLettersButReal_ReturnsTrue(string answer) =>
        FlashcardEligibility.IsEligible(NormalStatement, answer).ShouldBeTrue();

    [Theory]
    [InlineData("¿Cuál de las siguientes medidas NO permite la Ley?")]
    [InlineData("Todos los siguientes son órganos, EXCEPTO:")]
    [InlineData("¿Cuál de estas afirmaciones es falsa?:")]
    [InlineData("Señale la respuesta incorrecta")]
    [InlineData("Indique la opción INCORRECTA")]
    [InlineData("Todas son derechos SALVO una")]
    public void IsEligible_StatementAskingForFalseOrException_ReturnsFalse(string statement) =>
        FlashcardEligibility.IsEligible(statement, NormalAnswer).ShouldBeFalse();

    [Theory]
    [InlineData("¿Qué índice se usa para el texto que no es de gran tamaño?")]
    [InlineData("Salvo acuerdo en contrario de las partes, ¿cuál es el plazo?")]
    [InlineData(NormalStatement)]
    public void IsEligible_LowercaseNoOrSalvo_ReturnsTrue(string statement) =>
        FlashcardEligibility.IsEligible(statement, NormalAnswer).ShouldBeTrue();
}
