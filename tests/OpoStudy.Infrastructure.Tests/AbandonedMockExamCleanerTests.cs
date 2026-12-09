using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Domain.Users;
using OpoStudy.Infrastructure.MockExams;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests;

/// <summary>
/// The cleanup is global to the table, so these tests live in one class (xunit runs a class sequentially) and each one starts
/// by deleting whatever was already expired. The fake clock is in the past, so mock exams of other test classes (created with the real clock) are never touched.
/// </summary>
public sealed class AbandonedMockExamCleanerTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Start = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(90);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    private static AbandonedMockExamCleaner NewCleaner(OpoStudyDbContext db, FakeTimeProvider time) =>
        new(db, time, Microsoft.Extensions.Options.Options.Create(new MockExamCleanupOptions()));

    private async Task<int> RunAsync(DateTimeOffset now)
    {
        await using var db = postgres.CreateContext();
        return await NewCleaner(db, new FakeTimeProvider(now)).DeleteExpiredAsync(Ct);
    }

    private async Task<(Exam Exam, List<Question> Questions)> SeedContentAsync(int questionCount)
    {
        var exam = Exam.Create(Unique("exam"), "Programador", "Diputación de Málaga", "C1");
        var topic = Topic.Create(exam.Id, "topic-1", 1, "Constitución", "Bloque I");
        var questions = Enumerable.Range(0, questionCount)
            .Select(_ => Question.Create(topic.Id, Unique("key"), "Statement?", "Explanation", "CE art. 1",
                [new("A", true), new("B", false), new("C", false), new("D", false)]))
            .ToList();

        await using var db = postgres.CreateContext();
        db.Exams.Add(exam);
        db.Topics.Add(topic);
        db.Questions.AddRange(questions);
        await db.SaveChangesAsync(Ct);
        return (exam, questions);
    }

    private async Task<QuizAttempt> SeedMockExamAsync(DateTimeOffset startedAt, bool submitted = false, User? user = null)
    {
        var (exam, questions) = await SeedContentAsync(3);
        var rules = MockExamRules.Create(1, "Exercise 1", 3, Duration, 10m, 0.25m, 5m);
        var attempt = QuizAttempt.CreateMockExam(
            (user ?? await SeedUserAsync()).Id, exam.Id, rules, [.. questions.Select(q => q.Id)], startedAt);
        if (submitted)
        {
            attempt.Submit(questions, new Dictionary<Guid, Guid> { [questions[0].Id] = questions[0].CorrectOption.Id }, startedAt.AddMinutes(10));
        }

        await using var db = postgres.CreateContext();
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(Ct);
        return attempt;
    }

    private async Task<User> SeedUserAsync()
    {
        var user = User.Create(Unique("uid"), Start);
        await using var db = postgres.CreateContext();
        db.Users.Add(user);
        await db.SaveChangesAsync(Ct);
        return user;
    }

    private async Task<(bool AttemptExists, int Answers)> StateAsync(Guid attemptId)
    {
        await using var db = postgres.CreateContext();
        var exists = await db.QuizAttempts.AnyAsync(a => a.Id == attemptId, Ct);
        var answers = await db.Database
            .SqlQuery<int>($"""SELECT COUNT(*)::int AS "Value" FROM quiz_answers WHERE quiz_attempt_id = {attemptId}""")
            .SingleAsync(Ct);
        return (exists, answers);
    }

    [Fact]
    public async Task DeleteExpiredAsync_UnsubmittedMockExamPastRetention_DeletesAttemptAndAnswers()
    {
        var attempt = await SeedMockExamAsync(Start);
        (await StateAsync(attempt.Id)).ShouldBe((true, 3));

        var deleted = await RunAsync(attempt.DeadlineAt!.Value + TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));

        deleted.ShouldBeGreaterThanOrEqualTo(1);
        (await StateAsync(attempt.Id)).ShouldBe((false, 0));
    }

    [Theory]
    [InlineData(-30)] // deadline not reached yet
    [InlineData(0)] // just expired
    [InlineData(23 * 60)] // expired 23 h ago
    [InlineData(24 * 60)] // expired exactly 24 h ago: the border is kept
    public async Task DeleteExpiredAsync_UnsubmittedMockExamWithinRetention_KeepsIt(int minutesPastDeadline)
    {
        var attempt = await SeedMockExamAsync(Start);

        await RunAsync(attempt.DeadlineAt!.Value + TimeSpan.FromMinutes(minutesPastDeadline));

        (await StateAsync(attempt.Id)).ShouldBe((true, 3));
    }

    [Fact]
    public async Task DeleteExpiredAsync_SubmittedMockExam_KeepsIt()
    {
        var attempt = await SeedMockExamAsync(Start, submitted: true);

        await RunAsync(Start.AddDays(30));

        (await StateAsync(attempt.Id)).ShouldBe((true, 3));
    }

    [Fact]
    public async Task DeleteExpiredAsync_UnfinishedRegularQuiz_KeepsIt()
    {
        var (exam, questions) = await SeedContentAsync(2);
        var user = await SeedUserAsync();
        var attempt = QuizAttempt.Create(user.Id, exam.Id, null, QuizMode.Random, [.. questions.Select(q => q.Id)], Start);
        await using (var db = postgres.CreateContext())
        {
            db.QuizAttempts.Add(attempt);
            await db.SaveChangesAsync(Ct);
        }

        await RunAsync(Start.AddDays(30));

        (await StateAsync(attempt.Id)).ShouldBe((true, 2));
    }

    [Fact]
    public async Task DeleteExpiredAsync_SeveralUsers_ReturnsDeletedCount()
    {
        await RunAsync(Start.AddDays(30)); // start from a clean state
        var old1 = await SeedMockExamAsync(Start);
        var old2 = await SeedMockExamAsync(Start.AddHours(1));
        var recent = await SeedMockExamAsync(Start.AddDays(10));

        var deleted = await RunAsync(Start.AddDays(5));

        deleted.ShouldBe(2);
        (await StateAsync(old1.Id)).AttemptExists.ShouldBeFalse();
        (await StateAsync(old2.Id)).AttemptExists.ShouldBeFalse();
        (await StateAsync(recent.Id)).AttemptExists.ShouldBeTrue();
    }

    private async Task<QuizAttempt> SeedOfficialExamAttemptAsync(DateTimeOffset startedAt, bool submitted = false)
    {
        var exam = Exam.Create(Unique("exam"), "Programador", "Diputación de Málaga", "C1");
        var official = OfficialExam.Create(
            exam.Id,
            Unique("official"),
            "Examen oficial",
            "Junta de Andalucía",
            "Acceso libre",
            new DateOnly(2025, 2, 22),
            90,
            1m,
            [new OfficialExamSource("Cuestionario", "https://example.org/a.pdf")],
            [new OfficialExamPart(1, "Primera parte", 3, 3m, null, 3)],
            []);
        var questions = Enumerable.Range(1, 3)
            .Select(_ => Question.CreateForOfficialExam(official.Id, Unique("official/key"), "Statement?", "Explanation", "Plantilla", [new("A", true), new("B", false)]))
            .ToList();
        official.SetQuestions([.. questions.Select((q, i) => new OfficialExamQuestionData(q.Id, i + 1, 1, false, false, null, null))]);
        var user = await SeedUserAsync();
        var attempt = QuizAttempt.CreateOfficialExam(user.Id, official, startedAt);
        if (submitted)
        {
            attempt.SubmitOfficialExam(official, questions, new Dictionary<Guid, Guid>(), startedAt.AddMinutes(10));
        }

        await using var db = postgres.CreateContext();
        db.Add(exam);
        db.Add(official);
        db.AddRange(questions);
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(Ct);
        return attempt;
    }

    [Fact]
    public async Task DeleteExpiredAsync_UnsubmittedOfficialExamPastRetention_DeletesAttemptAndAnswers()
    {
        var attempt = await SeedOfficialExamAttemptAsync(Start);
        (await StateAsync(attempt.Id)).ShouldBe((true, 3));

        await RunAsync(attempt.DeadlineAt!.Value + TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));

        (await StateAsync(attempt.Id)).ShouldBe((false, 0));
    }

    [Theory]
    [InlineData(-30)]
    [InlineData(24 * 60)]
    public async Task DeleteExpiredAsync_UnsubmittedOfficialExamWithinRetention_KeepsIt(int minutesPastDeadline)
    {
        var attempt = await SeedOfficialExamAttemptAsync(Start);

        await RunAsync(attempt.DeadlineAt!.Value + TimeSpan.FromMinutes(minutesPastDeadline));

        (await StateAsync(attempt.Id)).ShouldBe((true, 3));
    }

    [Fact]
    public async Task DeleteExpiredAsync_SubmittedOfficialExam_KeepsIt()
    {
        var attempt = await SeedOfficialExamAttemptAsync(Start, submitted: true);

        await RunAsync(Start.AddDays(30));

        (await StateAsync(attempt.Id)).ShouldBe((true, 3));
    }
}
