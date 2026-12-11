using Microsoft.EntityFrameworkCore;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Gradings;
using OpoStudy.Domain.LegalNorms;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Domain.StudyPlans;
using OpoStudy.Domain.Users;

namespace OpoStudy.Infrastructure.Persistence;

public sealed class OpoStudyDbContext(DbContextOptions<OpoStudyDbContext> options) : DbContext(options)
{
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<ExamExercise> ExamExercises => Set<ExamExercise>();
    public DbSet<ReviewSheet> ReviewSheets => Set<ReviewSheet>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<PracticalCase> PracticalCases => Set<PracticalCase>();
    public DbSet<OfficialExam> OfficialExams => Set<OfficialExam>();
    public DbSet<Grading> Gradings => Set<Grading>();
    public DbSet<User> Users => Set<User>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<DailyActivity> DailyActivities => Set<DailyActivity>();
    public DbSet<ReviewSchedule> ReviewSchedules => Set<ReviewSchedule>();
    public DbSet<QuestionBookmark> QuestionBookmarks => Set<QuestionBookmark>();
    public DbSet<QuestionNote> QuestionNotes => Set<QuestionNote>();
    public DbSet<QuestionReport> QuestionReports => Set<QuestionReport>();
    public DbSet<ExamDate> ExamDates => Set<ExamDate>();
    public DbSet<LegalNorm> LegalNorms => Set<LegalNorm>();

    /// <summary>
    /// Shared conventions (snake_case tables and columns). Applied when registering the context because Aspire
    /// uses DbContext pooling, which does not allow <c>OnConfiguring</c>. Use it in the app, the tests and the EF tools.
    /// </summary>
    public static void ApplyConventions(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        optionsBuilder.UseSnakeCaseNamingConvention();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OpoStudyDbContext).Assembly);
    }
}