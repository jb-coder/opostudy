namespace OpoStudy.Domain.Gradings;

/// <summary>What a part of the current grading can be compared against in the previous one.</summary>
/// <param name="Order">Order of the part.</param>
/// <param name="PreviousScore">Score of the part in the previous grading; <c>null</c> if there is no such part or its maximum points changed.</param>
/// <param name="PreviousAwarded">Per criterion of the current part (by position): points awarded in the previous grading, or <c>null</c> if the rubric changed there.</param>
public sealed record PartComparison(int Order, decimal? PreviousScore, IReadOnlyList<decimal?> PreviousAwarded);

/// <summary>Pure comparison of two completed gradings of the same case (spec 0073).</summary>
public static class GradingComparison
{
    /// <summary>
    /// Parts are paired by <see cref="GradingAnswer.Order"/>; criteria by position, only if description and points match.
    /// Empty unless both gradings are completed.
    /// </summary>
    public static IReadOnlyList<PartComparison> Compare(Grading previous, Grading current)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(current);

        if (previous.Status != GradingStatus.Completed || current.Status != GradingStatus.Completed)
        {
            return [];
        }

        var previousAnswers = previous.Answers;
        var result = new List<PartComparison>();
        foreach (var answer in current.Answers)
        {
            var before = previousAnswers.FirstOrDefault(a => a.Order == answer.Order);
            if (before is null)
            {
                result.Add(new PartComparison(answer.Order, null, [.. answer.Criteria.Select(_ => (decimal?)null)]));
                continue;
            }

            var previousScore = before.MaxPoints == answer.MaxPoints ? before.Score : null;
            var awarded = answer.Criteria
                .Select((criterion, i) =>
                    i < before.Criteria.Count
                    && before.Criteria[i].Description == criterion.Description
                    && before.Criteria[i].Points == criterion.Points
                        ? before.Criteria[i].Awarded
                        : null)
                .ToArray();
            result.Add(new PartComparison(answer.Order, previousScore, awarded));
        }

        return result;
    }
}
