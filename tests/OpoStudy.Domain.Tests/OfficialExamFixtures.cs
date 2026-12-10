using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;

namespace OpoStudy.Domain.Tests;

/// <summary>An official exam shaped like the Junta de Andalucía C1.2003 one, with a real <see cref="Question"/> for each of its numbers.</summary>
internal sealed class OfficialExamFixture
{
    // Part 1: 75 ordinary (1-75) + 4 reserve (151-154). Part 2: 25 ordinary (76-100) + 3 reserve (155-157).
    private static readonly int[] Part1 = [.. Enumerable.Range(1, 75)];
    private static readonly int[] Part1Reserve = [151, 152, 153, 154];
    private static readonly int[] Part2 = [.. Enumerable.Range(76, 25)];
    private static readonly int[] Part2Reserve = [155, 156, 157];

    private OfficialExamFixture(OfficialExam exam, Dictionary<int, Question> questions)
    {
        Exam = exam;
        Questions = questions;
    }

    public OfficialExam Exam { get; }

    /// <summary>The questions by their number in the questionnaire; the correct option of each is the one with order <c>number % 4</c>.</summary>
    public Dictionary<int, Question> Questions { get; }

    public Guid Id(int number) => Questions[number].Id;

    public Guid CorrectOption(int number) => Questions[number].CorrectOption.Id;

    public Guid WrongOption(int number) => Questions[number].Options.First(o => !o.IsCorrect).Id;

    public static OfficialExamFixture Create(params int[] annulled)
    {
        var exam = NewExam();
        var questions = Part1.Concat(Part1Reserve).Concat(Part2).Concat(Part2Reserve)
            .ToDictionary(
                n => n,
                n => Question.CreateForOfficialExam(exam.Id, $"official/test/{n:D3}", $"Statement {n}?", "Explanation", "Plantilla definitiva", QuestionTests.Options(4, n % 4)));
        var data = questions.Select(pair => new OfficialExamQuestionData(
            pair.Value.Id,
            pair.Key,
            pair.Key is >= 76 and <= 100 or >= 155 ? 2 : 1,
            pair.Key >= 151,
            annulled.Contains(pair.Key),
            pair.Key == 84 ? "A" : null,
            pair.Key == 26 ? "La norma ha cambiado." : null)).ToList();
        exam.SetQuestions(data);
        return new OfficialExamFixture(exam, questions);
    }

    public static OfficialExam NewExam(
        decimal passScore = 48m,
        IReadOnlyList<OfficialExamPart>? parts = null,
        IReadOnlyList<OfficialExamSource>? sources = null,
        IReadOnlyList<OfficialExamCase>? cases = null,
        int durationMinutes = 180,
        string slug = "junta-andalucia-c12003-libre-2025") =>
        OfficialExam.Create(
            Guid.CreateVersion7(),
            slug,
            "Ayudantes Técnicos, opción Informática (C1.2003)",
            "Junta de Andalucía",
            "Acceso libre, OEP 2022 y 2023",
            new DateOnly(2025, 2, 22),
            durationMinutes,
            passScore,
            sources ?? [new OfficialExamSource("Cuestionario", "https://example.org/cuestionario.pdf")],
            parts ?? DefaultParts(),
            cases ?? [new OfficialExamCase("A", "Supuesto A", "Un funcionario tiene que presentar una documentación.")]);

    public static OfficialExamPart[] DefaultParts() =>
    [
        new(1, "Primera parte (teórica)", 75, 90m, 36m, 3),
        new(2, "Segunda parte (práctica)", 25, 30m, 12m, 3),
    ];
}