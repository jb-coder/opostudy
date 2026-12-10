using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Features.Quizzes;
using OpoStudy.Api.Features.StudyPlans;
using OpoStudy.Contracts.DailySessions;
using OpoStudy.Domain.DailySessions;
using OpoStudy.Domain.Users;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.DailySessions;

/// <summary>Composes today's session for the preview and for the creation of the quiz (spec 0063).</summary>
internal static class DailySessionQueries
{
    public static async Task<(DailySessionPlan Plan, int Size, Dictionary<Guid, Guid> TopicOf)> ComposeAsync(
        OpoStudyDbContext db, User user, Guid examId, DateOnly today, CancellationToken cancellationToken)
    {
        var userId = user.Id;
        var studyPlan = await StudyPlanQueries.GetAsync(db, userId, examId, today, user.DailyGoal, cancellationToken);
        var size = DailySessionPlanner.Size(user.DailyGoal, studyPlan.SuggestedDailyGoal);

        // Weakest topics first: readiness, then coverage, then number (topics without active questions are not listed).
        var topicOrder = studyPlan.Topics
            .OrderBy(t => t.ReadinessPercent)
            .ThenBy(t => t.CoveragePercent)
            .ThenBy(t => t.Number)
            .Select(t => t.TopicId)
            .ToList();

        var scoped = db.Questions.Where(q => q.IsActive && db.Topics.Any(t => t.Id == q.TopicId && t.ExamId == examId));

        var due = (await db.ReviewSchedules
                .AsNoTracking()
                .Where(r => r.UserId == userId && r.DueOn <= today)
                .Join(scoped, r => r.QuestionId, q => q.Id, (r, q) => new { q.Id, q.TopicId, r.DueOn })
                .ToListAsync(cancellationToken))
            .ToList();

        var mistakes = await MistakeQueries.PendingMistakes(db, userId)
            .Join(scoped, m => m.QuestionId, q => q.Id, (m, q) => new { q.Id, q.TopicId })
            .ToListAsync(cancellationToken);

        var answered = AnsweredQuestionQueries.AnsweredQuestionIds(db, userId);
        var unseen = await scoped
            .Where(q => !answered.Contains(q.Id))
            .Select(q => new { q.Id, TopicId = q.TopicId!.Value })
            .ToListAsync(cancellationToken);

        var topicOf = new Dictionary<Guid, Guid>();
        foreach (var row in due)
        {
            topicOf[row.Id] = row.TopicId!.Value;
        }

        foreach (var row in mistakes)
        {
            topicOf[row.Id] = row.TopicId!.Value;
        }

        foreach (var row in unseen)
        {
            topicOf[row.Id] = row.TopicId;
        }

        var unseenByTopic = GroupByTopic(topicOrder, unseen.Select(u => (u.Id, u.TopicId)));

        IReadOnlyList<TopicCandidates> practice = [];
        // A question can be due and a mistake at the same time: count it once.
        var reviewCount = due.Select(d => d.Id).Union(mistakes.Select(m => m.Id)).Count();
        if (reviewCount + unseen.Count < size)
        {
            var seen = await scoped
                .Where(q => answered.Contains(q.Id))
                .Select(q => new { q.Id, TopicId = q.TopicId!.Value })
                .ToListAsync(cancellationToken);
            foreach (var row in seen)
            {
                topicOf[row.Id] = row.TopicId;
            }

            practice = GroupByTopic(topicOrder, seen.Select(s => (s.Id, s.TopicId)));
        }

        var candidates = new DailySessionCandidates(
            [.. due.Select(d => new DueCandidate(d.Id, d.DueOn))],
            [.. mistakes.Select(m => m.Id)],
            unseenByTopic,
            practice);
        return (DailySessionPlanner.Compose(size, candidates, Random.Shared), size, topicOf);
    }

    public static async Task<DailySessionResponse> PreviewAsync(
        OpoStudyDbContext db, User user, Guid examId, DateOnly today, CancellationToken cancellationToken)
    {
        var (plan, size, topicOf) = await ComposeAsync(db, user, examId, today, cancellationToken);

        var userId = user.Id;
        var activity = await db.DailyActivities
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.Date == today)
            .Select(a => new { a.AnsweredCount, a.IsGoalMet })
            .FirstOrDefaultAsync(cancellationToken);

        return new DailySessionResponse(
            examId,
            today,
            size,
            plan.Items.Count,
            plan.Count(DailySessionSource.Due),
            plan.Count(DailySessionSource.Mistake),
            plan.Count(DailySessionSource.Unseen),
            plan.Count(DailySessionSource.Practice),
            user.DailyGoal,
            activity?.AnsweredCount ?? 0,
            activity?.IsGoalMet ?? false,
            [.. plan.Items.Select(i => new DailySessionItemResponse(i.QuestionId, topicOf[i.QuestionId], i.Source.ToString()))]);
    }

    // Topics keep the given order; topics without candidates are left out.
    private static List<TopicCandidates> GroupByTopic(List<Guid> topicOrder, IEnumerable<(Guid QuestionId, Guid TopicId)> rows)
    {
        var byTopic = rows.ToLookup(r => r.TopicId, r => r.QuestionId);
        return
        [
            .. topicOrder
                .Where(byTopic.Contains)
                .Select(topicId => new TopicCandidates(topicId, [.. byTopic[topicId]])),
        ];
    }
}
