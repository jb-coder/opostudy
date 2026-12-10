using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Mobile.Core.MockExams;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class OfficialExamTextsTests
{
    [Fact]
    public void NotPassedReason_SeveralReasons_OnePerLine()
    {
        var result = Result(
            score: 0.80m,
            Part(1, score: 0m, passScore: 36m, passed: false),
            Part(2, score: 0.80m, passScore: 12m, passed: false));

        OfficialExamTexts.NotPassedReason(result).ShouldBe(string.Join(
            Environment.NewLine,
            "No llegas al mínimo de la primera parte (36)",
            "No llegas al mínimo de la segunda parte (12)",
            "No llegas a la nota para aprobar (48)"));
    }

    [Fact]
    public void NotPassedReason_Passed_IsEmpty()
    {
        var result = Result(score: 69.60m, Part(1, score: 54m, passScore: 36m, passed: true)) with { Passed = true };

        OfficialExamTexts.NotPassedReason(result).ShouldBeEmpty();
    }

    private static OfficialExamPartResultResponse Part(int number, decimal score, decimal passScore, bool passed) =>
        new(number, $"Parte {number}", 25, 0, 0, 25, 1.2m, 3, score, 30m, passScore, passed);

    private static OfficialExamResultResponse Result(decimal score, params OfficialExamPartResultResponse[] parts) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Examen",
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch,
            SubmittedLate: false,
            score,
            MaxScore: 120m,
            PassScore: 48m,
            Passed: false,
            parts,
            [],
            [],
            []);
}