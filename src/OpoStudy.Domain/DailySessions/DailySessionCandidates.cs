namespace OpoStudy.Domain.DailySessions;

/// <summary>A spaced review due on <paramref name="DueOn"/>.</summary>
public sealed record DueCandidate(Guid QuestionId, DateOnly DueOn);

/// <summary>Candidate questions of one topic.</summary>
public sealed record TopicCandidates(Guid TopicId, IReadOnlyList<Guid> QuestionIds);

/// <summary>
/// Everything the daily session can be made of. The topic lists must already be sorted from the weakest topic to the strongest.
/// </summary>
public sealed record DailySessionCandidates(
    IReadOnlyList<DueCandidate> Due,
    IReadOnlyList<Guid> Mistakes,
    IReadOnlyList<TopicCandidates> Unseen,
    IReadOnlyList<TopicCandidates> Practice);
