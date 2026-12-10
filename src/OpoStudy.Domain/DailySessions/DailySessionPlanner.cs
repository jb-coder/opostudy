using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.DailySessions;

/// <summary>Pure rules that compose the daily session: due reviews, then mistakes, then unseen questions, then practice.</summary>
public static class DailySessionPlanner
{
    /// <summary>Number of weakest topics the unseen and practice questions are spread over at the same time.</summary>
    public const int FocusTopics = 3;

    /// <summary>Size of the session: never below the daily goal, never above the maximum of a quiz.</summary>
    public static int Size(int dailyGoal, int? suggestedDailyGoal) =>
        Math.Min(Math.Max(dailyGoal, suggestedDailyGoal ?? 0), Limits.MaxQuestionsPerQuiz);

    public static DailySessionPlan Compose(int size, DailySessionCandidates candidates, Random random)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(random);

        var items = new List<DailySessionItem>();
        if (size <= 0)
        {
            return new DailySessionPlan(items);
        }

        var chosen = new HashSet<Guid>();

        // Most overdue first; random among the same day.
        foreach (var due in candidates.Due.OrderBy(d => d.DueOn).ThenBy(_ => random.Next()))
        {
            if (items.Count >= size)
            {
                return new DailySessionPlan(items);
            }

            if (chosen.Add(due.QuestionId))
            {
                items.Add(new DailySessionItem(due.QuestionId, DailySessionSource.Due));
            }
        }

        foreach (var mistake in candidates.Mistakes.OrderBy(_ => random.Next()))
        {
            if (items.Count >= size)
            {
                return new DailySessionPlan(items);
            }

            if (chosen.Add(mistake))
            {
                items.Add(new DailySessionItem(mistake, DailySessionSource.Mistake));
            }
        }

        FillByTopics(items, chosen, size, candidates.Unseen, DailySessionSource.Unseen, random);
        FillByTopics(items, chosen, size, candidates.Practice, DailySessionSource.Practice, random);
        return new DailySessionPlan(items);
    }

    /// <summary>
    /// Round-robin over the first <see cref="FocusTopics"/> topics that still have candidates; when one runs out the next
    /// topic of the list takes its place.
    /// </summary>
    private static void FillByTopics(
        List<DailySessionItem> items,
        HashSet<Guid> chosen,
        int size,
        IReadOnlyList<TopicCandidates> topics,
        DailySessionSource source,
        Random random)
    {
        // Shuffled queues; ids already chosen by a higher priority are skipped when they come up.
        var queues = topics
            .Select(t => new Queue<Guid>(t.QuestionIds.Where(id => !chosen.Contains(id)).Distinct().OrderBy(_ => random.Next())))
            .ToList();

        var focus = new List<Queue<Guid>>();
        var next = 0;
        while (items.Count < size)
        {
            focus.RemoveAll(q => q.Count == 0);
            while (focus.Count < FocusTopics && next < queues.Count)
            {
                var queue = queues[next++];
                if (queue.Count > 0)
                {
                    focus.Add(queue);
                }
            }

            if (focus.Count == 0)
            {
                return;
            }

            foreach (var queue in focus)
            {
                if (items.Count >= size)
                {
                    return;
                }

                // A question can be listed under two topics only by mistake, but never repeat it.
                while (queue.Count > 0)
                {
                    var id = queue.Dequeue();
                    if (chosen.Add(id))
                    {
                        items.Add(new DailySessionItem(id, source));
                        break;
                    }
                }
            }
        }
    }
}
