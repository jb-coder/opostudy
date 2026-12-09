using Microsoft.EntityFrameworkCore;

using OpoStudy.Api.Features.Quizzes;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Domain.StudyPlans;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.StudyPlans;

/// <summary>Read-only study-plan queries: three aggregated queries, no answers loaded in memory.</summary>
internal static class StudyPlanQueries
{
    public static async Task<StudyPlanResponse> GetAsync(
        OpoStudyDbContext db, Guid userId, Guid examId, DateOnly today, int dailyGoal, CancellationToken cancellationToken)
    {
        var examDate = await db.ExamDates
            .AsNoTracking()
            .Where(d => d.UserId == userId && d.ExamId == examId)
            .Select(d => (DateOnly?)d.Date)
            .SingleOrDefaultAsync(cancellationToken);

        // Available: active questions of the exam's topics (the count is 0 for topics without questions).
        var topics = await db.Topics
            .AsNoTracking()
            .Where(t => t.ExamId == examId)
            .Select(t => new
            {
                t.Id,
                t.Number,
                t.Title,
                t.Section,
                Available = db.Questions.Count(q => q.TopicId == t.Id && q.IsActive),
            })
            .ToListAsync(cancellationToken);

        // Seen: available questions with at least one graded answer of the user.
        var answeredIds = AnsweredQuestionQueries.AnsweredQuestionIds(db, userId);
        var seen = (await (
            from q in db.Questions
            join t in db.Topics on q.TopicId equals t.Id
            where t.ExamId == examId && q.IsActive && answeredIds.Contains(q.Id)
            group q by t.Id into g
            select new { TopicId = g.Key, Seen = g.Count() })
            .AsNoTracking()
            .ToListAsync(cancellationToken))
            .ToDictionary(r => r.TopicId, r => r.Seen);

        // Answered and correct answers per topic of the question, as in the statistics.
        var answers = (await (
            from x in db.Set<QuizAnswer>()
            join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
            join q in db.Questions on x.QuestionId equals q.Id
            where a.UserId == userId && a.ExamId == examId && x.IsCorrect != null && q.TopicId != null
            group x by q.TopicId into g
            select new { TopicId = g.Key!.Value, Answered = g.Count(), Correct = g.Count(x => x.IsCorrect == true) })
            .AsNoTracking()
            .ToListAsync(cancellationToken))
            .ToDictionary(r => r.TopicId);

        var rows = topics
            .Where(t => t.Available > 0)
            .OrderBy(t => t.Number)
            .Select(t =>
            {
                var topicSeen = seen.GetValueOrDefault(t.Id);
                var (answered, correct) = answers.TryGetValue(t.Id, out var a) ? (a.Answered, a.Correct) : (0, 0);
                var readiness = StudyPlan.ReadinessPercent(topicSeen, t.Available, correct, answered);
                return new TopicReadinessResponse(
                    t.Id, t.Number, t.Title, t.Section, t.Available, topicSeen, answered, correct,
                    StudyPlan.CoveragePercent(topicSeen, t.Available),
                    readiness,
                    StudyPlan.ReadinessFor(topicSeen, readiness).ToString());
            })
            .ToList();

        var totalAvailable = rows.Sum(r => r.AvailableQuestionCount);
        var totalSeen = rows.Sum(r => r.SeenQuestionCount);
        var totalAnswered = answers.Values.Where(a => rows.Any(r => r.TopicId == a.TopicId)).Sum(a => a.Answered);
        var totalCorrect = answers.Values.Where(a => rows.Any(r => r.TopicId == a.TopicId)).Sum(a => a.Correct);
        var pending = totalAvailable - totalSeen;
        var readinessPercent = StudyPlan.ReadinessPercent(totalSeen, totalAvailable, totalCorrect, totalAnswered);

        var daysLeft = examDate is { } date ? StudyPlan.DaysLeft(date, today) : (int?)null;
        var suggested = daysLeft is { } left ? StudyPlan.SuggestedDailyGoal(pending, left) : null;

        return new StudyPlanResponse(
            examId,
            today,
            examDate,
            daysLeft,
            suggested,
            dailyGoal,
            totalAvailable,
            totalSeen,
            pending,
            StudyPlan.CoveragePercent(totalSeen, totalAvailable),
            readinessPercent,
            StudyPlan.ReadinessFor(totalSeen, readinessPercent).ToString(),
            rows);
    }
}
