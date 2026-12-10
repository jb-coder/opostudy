using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class OfficialExamConfiguration : IEntityTypeConfiguration<OfficialExam>
{
    public void Configure(EntityTypeBuilder<OfficialExam> builder)
    {
        builder.ToTable("official_exams");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Slug).HasMaxLength(Limits.Slug);
        builder.Property(e => e.Title).HasMaxLength(Limits.Name);
        builder.Property(e => e.Organization).HasMaxLength(Limits.Name);
        builder.Property(e => e.CallReference).HasMaxLength(Limits.CallReference);
        builder.Property(e => e.PassScore).HasPrecision(6, 2);
        builder.Ignore(e => e.MaxScore);
        builder.Ignore(e => e.OrderedQuestions);

        builder.HasOne<Exam>().WithMany().HasForeignKey(e => e.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.ExamId, e.Slug }).IsUnique();

        // Sources, parts and cases are small value lists that always travel with the exam: jsonb columns.
        builder.OwnsMany(e => e.Sources, sources => sources.ToJson("sources"));
        builder.OwnsMany(e => e.Parts, parts => parts.ToJson("parts"));
        builder.OwnsMany(e => e.Cases, cases => cases.ToJson("cases"));
        builder.Navigation(e => e.Sources).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(e => e.Parts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(e => e.Cases).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(e => e.Questions).WithOne().HasForeignKey(q => q.OfficialExamId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Questions).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}

internal sealed class OfficialExamQuestionConfiguration : IEntityTypeConfiguration<OfficialExamQuestion>
{
    public void Configure(EntityTypeBuilder<OfficialExamQuestion> builder)
    {
        builder.ToTable("official_exam_questions");
        builder.HasKey(q => new { q.OfficialExamId, q.QuestionId });
        builder.Property(q => q.CaseCode).HasMaxLength(Limits.CaseCode);
        builder.Property(q => q.OutdatedNote).HasMaxLength(Limits.OutdatedNote);
        builder.HasIndex(q => new { q.OfficialExamId, q.Number }).IsUnique();
        builder.HasIndex(q => q.QuestionId);

        builder.HasOne<Question>().WithMany().HasForeignKey(q => q.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}
