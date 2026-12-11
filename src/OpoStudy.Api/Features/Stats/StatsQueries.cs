using Microsoft.EntityFrameworkCore;

using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Stats;
using OpoStudy.Domain.Common;
using OpoStudy.Domain.Gradings;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Domain.Users;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.Stats;

/// <summary>Read-only statistics queries. Every query filters by the user and projects straight from SQL: attempts, answers and rubrics are never materialized.</summary>
internal static class StatsQueries
{
    private const int PaceWeeks = 8;

    public static async Task<QuizStatsResponse> GetQuizStatsAsync(OpoStudyDbContext db, Guid userId, Guid examId, CancellationToken cancellationToken)
    {
        // Counts per topic of the question (not of the quiz), so random quizzes and reviews count too.
        var answered = await (
            from x in db.Set<QuizAnswer>()
            join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
            join q in db.Questions on x.QuestionId equals q.Id
            where a.UserId == userId && a.ExamId == examId && x.IsCorrect != null && q.TopicId != null
            group x by q.TopicId into g
            select new
            {
                TopicId = g.Key,
                Answered = g.Count(),
                Correct = g.Count(x => x.IsCorrect == true),
                Last = g.Max(x => x.AnsweredAt),
                Timed = g.Count(x => x.TimeSpentMs != null),
                TimeSum = g.Sum(x => (long?)x.TimeSpentMs) ?? 0,
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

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

        var finished = await db.QuizAttempts
            .AsNoTracking()
            .CountAsync(a => a.UserId == userId && a.ExamId == examId && a.FinishedAt != null, cancellationToken);

        var byTopic = topics.ToDictionary(t => t.Id);
        var rows = answered
            .Where(r => r.TopicId is { } answeredTopicId && byTopic.ContainsKey(answeredTopicId) && r.Last is not null)
            .Select(r =>
            {
                var t = byTopic[r.TopicId!.Value];
                return new TopicStatsResponse(t.Id, t.Number, t.Title, t.Section, r.Answered, r.Correct, r.Last!.Value, t.Available, AverageSeconds(r.TimeSum, r.Timed));
            })
            .ToList();

        // Weakest first. Ratios are compared by cross-multiplication (exact), then more answers, then topic number.
        rows.Sort((a, b) =>
        {
            var byRatio = ((long)a.CorrectCount * b.AnsweredCount).CompareTo((long)b.CorrectCount * a.AnsweredCount);
            if (byRatio != 0)
            {
                return byRatio;
            }

            var byAnswered = b.AnsweredCount.CompareTo(a.AnsweredCount);
            return byAnswered != 0 ? byAnswered : a.Number.CompareTo(b.Number);
        });

        return new QuizStatsResponse(
            rows.Sum(r => r.AnsweredCount),
            rows.Sum(r => r.CorrectCount),
            finished,
            topics.Count(t => t.Available > 0),
            rows);
    }

    /// <summary>Accuracy by declared confidence (one grouped query) and the guessing advice for the penalty of the exam.</summary>
    public static async Task<ConfidenceStatsResponse> GetConfidenceStatsAsync(OpoStudyDbContext db, Guid userId, Guid examId, CancellationToken cancellationToken)
    {
        var rows = await (
            from x in db.Set<QuizAnswer>()
            join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
            where a.UserId == userId && a.ExamId == examId && x.IsCorrect != null && x.Confidence != null
            group x by x.Confidence into g
            select new
            {
                Confidence = g.Key,
                Answered = g.Count(),
                Correct = g.Count(x => x.IsCorrect == true),
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var sure = rows.FirstOrDefault(r => r.Confidence == AnswerConfidence.Sure);
        var unsure = rows.FirstOrDefault(r => r.Confidence == AnswerConfidence.Unsure);
        var unsureAnswered = unsure?.Answered ?? 0;
        var unsureCorrect = unsure?.Correct ?? 0;

        // The penalty of the exam is the one of its first exercise.
        decimal? penaltyRatio = await db.ExamExercises
            .AsNoTracking()
            .Where(e => e.ExamId == examId)
            .OrderBy(e => e.Number)
            .Select(e => (decimal?)e.PenaltyRatio)
            .FirstOrDefaultAsync(cancellationToken);

        var advice = GuessingStrategy.Advise(unsureAnswered, unsureCorrect, penaltyRatio);
        decimal? breakEven = penaltyRatio is { } p ? Math.Round(GuessingStrategy.BreakEven(p) * 100, 1, MidpointRounding.AwayFromZero) : null;
        decimal? netPerTen = penaltyRatio is { } ratio && unsureAnswered >= GuessingStrategy.MinUnsureAnswers
            ? GuessingStrategy.NetPerTen(unsureAnswered, unsureCorrect, ratio)
            : null;

        return new ConfidenceStatsResponse(
            sure?.Answered ?? 0,
            sure?.Correct ?? 0,
            unsureAnswered,
            unsureCorrect,
            penaltyRatio,
            breakEven,
            netPerTen,
            advice.ToString());
    }

    /// <summary>
    /// Average time per answer against the pace of the real exam, and the last <see cref="PaceWeeks"/> weeks (Monday to Sunday, in the
    /// time zone of the user). Both are grouped in the database; answers are never loaded.
    /// </summary>
    public static async Task<PaceStatsResponse> GetPaceStatsAsync(
        OpoStudyDbContext db, User user, Guid examId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var total = await (
            from x in db.Set<QuizAnswer>()
            join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
            join q in db.Questions on x.QuestionId equals q.Id
            where a.UserId == user.Id && a.ExamId == examId && x.IsCorrect != null && q.TopicId != null && x.TimeSpentMs != null
            group x by 1 into g
            select new { Count = g.Count(), Sum = g.Sum(x => (long?)x.TimeSpentMs) ?? 0 })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        // The pace of the exam is the one of its first exercise.
        var exercise = await db.ExamExercises
            .AsNoTracking()
            .Where(e => e.ExamId == examId)
            .OrderBy(e => e.Number)
            .Select(e => new { e.QuestionCount, e.DurationMinutes })
            .FirstOrDefaultAsync(cancellationToken);

        // Start of every week as a UTC instant; bucket i holds the answers from starts[i] to starts[i + 1].
        var zone = TimeZoneInfo.FindSystemTimeZoneById(user.TimeZone);
        var today = user.TodayAt(now);
        var firstWeek = today.AddDays(-(((int)today.DayOfWeek + 6) % 7) - 7 * (PaceWeeks - 1));
        var weekStarts = Enumerable.Range(0, PaceWeeks).Select(i => firstWeek.AddDays(7 * i)).ToArray();
        var starts = weekStarts.Select(d => StartOfDayUtc(d, zone)).ToArray();

        var buckets = await (
            from x in db.Set<QuizAnswer>()
            join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
            join q in db.Questions on x.QuestionId equals q.Id
            where a.UserId == user.Id && a.ExamId == examId && x.IsCorrect != null && q.TopicId != null
                && x.TimeSpentMs != null && x.AnsweredAt >= starts[0]
            group x by (x.AnsweredAt >= starts[7] ? 7
                : x.AnsweredAt >= starts[6] ? 6
                : x.AnsweredAt >= starts[5] ? 5
                : x.AnsweredAt >= starts[4] ? 4
                : x.AnsweredAt >= starts[3] ? 3
                : x.AnsweredAt >= starts[2] ? 2
                : x.AnsweredAt >= starts[1] ? 1
                : 0) into g
            select new { Week = g.Key, Count = g.Count(), Sum = g.Sum(x => (long?)x.TimeSpentMs) ?? 0 })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var weeks = weekStarts
            .Select((start, i) =>
            {
                var bucket = buckets.FirstOrDefault(b => b.Week == i);
                return new PaceWeekResponse(start, bucket?.Count ?? 0, bucket is null ? null : AverageSeconds(bucket.Sum, bucket.Count));
            })
            .ToList();

        return new PaceStatsResponse(
            total?.Count ?? 0,
            total is null ? null : AverageSeconds(total.Sum, total.Count),
            exercise is { QuestionCount: > 0 } ? AnswerTiming.ExamSecondsPerQuestion(TimeSpan.FromMinutes(exercise.DurationMinutes), exercise.QuestionCount) : null,
            exercise?.QuestionCount,
            exercise?.DurationMinutes,
            weeks);
    }

    public static async Task<PracticalCaseStatsResponse> GetPracticalCaseStatsAsync(OpoStudyDbContext db, Guid userId, Guid examId, CancellationToken cancellationToken)
    {
        var gradings = await (
            from g in db.Gradings
            join c in db.PracticalCases on g.PracticalCaseId equals c.Id
            where g.UserId == userId && c.ExamId == examId && g.Status == GradingStatus.Completed
                && g.Score != null && g.MaxPoints > 0
            select new Row(g.Id, c.Id, c.Title, c.Section, g.SubmittedAt, g.Score!.Value, g.MaxPoints))
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (gradings.Count == 0)
        {
            return new PracticalCaseStatsResponse(0, null, [], []);
        }

        var average = Round(gradings.Average(r => r.Score * 100m / r.MaxPoints));

        var best = gradings
            .GroupBy(r => r.CaseId)
            .Select(group =>
            {
                var top = group.Aggregate((a, b) => IsBetter(b, a) ? b : a);
                return new CaseBestScoreResponse(top.CaseId, top.Title, top.Section, group.Count(), top.Id, top.Score, top.MaxPoints, Percent(top));
            })
            .OrderBy(b => b.CaseTitle, StringComparer.Ordinal)
            .ThenBy(b => b.PracticalCaseId)
            .ToList();

        var recent = gradings
            .OrderByDescending(r => r.SubmittedAt)
            .ThenByDescending(r => r.Id)
            .Take(Limits.RecentScoresCount)
            .Reverse()
            .Select(r => new CaseScoreResponse(r.Id, r.Title, r.SubmittedAt, r.Score, r.MaxPoints, Percent(r)))
            .ToList();

        return new PracticalCaseStatsResponse(gradings.Count, average, best, recent);
    }

    public static async Task<IReadOnlyList<DayActivityResponse>> GetActivityAsync(
        OpoStudyDbContext db, Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await db.DailyActivities
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.Date >= from && a.Date <= to)
            .Where(a => a.AnsweredCount > 0 || a.XpEarned > 0 || a.GoalMetAt != null || a.FreezeUsedAt != null)
            .OrderBy(a => a.Date)
            .Select(a => new DayActivityResponse(a.Date, a.AnsweredCount, a.Goal, a.GoalMetAt != null, a.FreezeUsedAt != null, a.XpEarned))
            .ToListAsync(cancellationToken);

    /// <summary>Whether <paramref name="a"/> beats <paramref name="b"/>: greater exact percentage, or the same one and more recent.</summary>
    private static bool IsBetter(Row a, Row b)
    {
        var byRatio = (a.Score * b.MaxPoints).CompareTo(b.Score * a.MaxPoints);
        if (byRatio != 0)
        {
            return byRatio > 0;
        }

        var bySubmitted = a.SubmittedAt.CompareTo(b.SubmittedAt);
        return bySubmitted != 0 ? bySubmitted > 0 : a.Id.CompareTo(b.Id) > 0;
    }

    private static decimal Percent(Row r) => Round(r.Score * 100m / r.MaxPoints);

    private static decimal? AverageSeconds(long sumMs, int count) =>
        count == 0 ? null : Round((decimal)sumMs / count / 1000m);

    /// <summary>Local midnight of <paramref name="date"/> as a UTC instant (a midnight skipped by a DST change moves to the next valid time).</summary>
    private static DateTimeOffset StartOfDayUtc(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(30);
        }

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }

    private static decimal Round(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private sealed record Row(Guid Id, Guid CaseId, string Title, string? Section, DateTimeOffset SubmittedAt, decimal Score, int MaxPoints);
}