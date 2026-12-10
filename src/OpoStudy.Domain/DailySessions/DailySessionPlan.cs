namespace OpoStudy.Domain.DailySessions;

/// <summary>A question of the daily session and why it is there.</summary>
public sealed record DailySessionItem(Guid QuestionId, DailySessionSource Source);

/// <summary>The questions of the daily session, in the order of the quiz.</summary>
public sealed record DailySessionPlan(IReadOnlyList<DailySessionItem> Items)
{
    public int Count(DailySessionSource source) => Items.Count(i => i.Source == source);
}
