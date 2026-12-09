using OpoStudy.Domain.Quizzes;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.Features.Quizzes;

internal static class AnsweredQuestionQueries
{
    /// <summary>
    /// Ids of the questions <paramref name="userId"/> has answered (<c>IsCorrect != null</c>) in any quiz, mock exams
    /// included. A question left blank in a mock exam does not count. Translated entirely to SQL.
    /// </summary>
    public static IQueryable<Guid> AnsweredQuestionIds(OpoStudyDbContext db, Guid userId) =>
        (from x in db.Set<QuizAnswer>()
         join a in db.QuizAttempts on x.QuizAttemptId equals a.Id
         where a.UserId == userId && x.IsCorrect != null
         select x.QuestionId).Distinct();
}
