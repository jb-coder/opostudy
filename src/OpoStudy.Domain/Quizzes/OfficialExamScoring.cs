using OpoStudy.Domain.Exams;

namespace OpoStudy.Domain.Quizzes;

/// <summary>Score of one part of an official exam. Only the evaluable questions count (see <see cref="OfficialExam.EvaluableQuestionIds(int)"/>).</summary>
/// <param name="ValuePerCorrect">Points of a correct answer: the maximum score of the part over its evaluable questions, not rounded.</param>
public sealed record OfficialExamPartScore(
    int Number,
    string Title,
    int EvaluableCount,
    int Correct,
    int Incorrect,
    int Blank,
    decimal ValuePerCorrect,
    int PenaltyDivisor,
    decimal Score,
    decimal MaxScore,
    decimal? PassScore,
    bool Passed);

/// <summary>Score of an official exam: <paramref name="Passed"/> needs the total pass score and the minimum of every part that has one.</summary>
public sealed record OfficialExamScore(IReadOnlyList<OfficialExamPartScore> Parts, decimal Total, bool Passed);

/// <summary>Scoring of an official exam as its call sets it: per part, <c>V × (A − E / divisor)</c> with <c>V</c> = maximum score over evaluable questions.</summary>
public static class OfficialExamScoring
{
    /// <summary><paramref name="outcomes"/> maps the id of each answered question to whether it was correct; the questions that are not in it are blank.</summary>
    public static OfficialExamScore Calculate(OfficialExam exam, IReadOnlyDictionary<Guid, bool> outcomes)
    {
        ArgumentNullException.ThrowIfNull(exam);
        ArgumentNullException.ThrowIfNull(outcomes);

        var parts = new List<OfficialExamPartScore>();
        foreach (var part in exam.Parts.OrderBy(p => p.Number))
        {
            var evaluable = exam.EvaluableQuestionIds(part.Number);
            var correct = evaluable.Count(id => outcomes.TryGetValue(id, out var isCorrect) && isCorrect);
            var incorrect = evaluable.Count(id => outcomes.TryGetValue(id, out var isCorrect) && !isCorrect);
            var blank = evaluable.Count - correct - incorrect;

            // Not rounded: with fewer evaluable questions than expected the value of each one adapts by itself (call rule 7.2.5).
            var value = evaluable.Count == 0 ? 0m : part.MaxScore / evaluable.Count;
            var penalty = part.PenaltyDivisor == 0 ? 0m : value * incorrect / part.PenaltyDivisor;
            var score = Math.Round(Math.Max(0m, (value * correct) - penalty), 2, MidpointRounding.AwayFromZero);

            parts.Add(new OfficialExamPartScore(
                part.Number,
                part.Title,
                evaluable.Count,
                correct,
                incorrect,
                blank,
                value,
                part.PenaltyDivisor,
                score,
                part.MaxScore,
                part.PassScore,
                part.PassScore is not { } minimum || score >= minimum));
        }

        var total = parts.Sum(p => p.Score);
        return new OfficialExamScore(parts, total, total >= exam.PassScore && parts.All(p => p.Passed));
    }
}
