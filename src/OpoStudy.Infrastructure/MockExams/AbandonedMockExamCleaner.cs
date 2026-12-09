using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Infrastructure.MockExams;

/// <summary>Deletes the mock exams that were started and never submitted, once their deadline is long past.</summary>
public sealed class AbandonedMockExamCleaner(
    OpoStudyDbContext db,
    TimeProvider time,
    IOptions<MockExamCleanupOptions> options)
{
    /// <summary>Deletes the expired unsubmitted mock exams (their answers cascade) and returns how many attempts were deleted.</summary>
    public async Task<int> DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        var limit = time.GetUtcNow() - options.Value.Retention;

        return await db.QuizAttempts
            .Where(a => a.Mode == QuizMode.MockExam
                && a.FinishedAt == null
                && a.StartedAt + a.MockExam!.Duration < limit)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
