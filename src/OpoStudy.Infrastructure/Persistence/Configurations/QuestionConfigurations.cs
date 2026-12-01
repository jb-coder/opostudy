using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("questions");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedNever();
        builder.Property(q => q.Key).HasMaxLength(Limits.Key);
        builder.Property(q => q.Statement).HasMaxLength(Limits.Statement);
        builder.Property(q => q.Explanation).HasMaxLength(Limits.Explanation);
        builder.Property(q => q.LegalReference).HasMaxLength(Limits.LegalReference);
        builder.Ignore(q => q.CorrectOption);

        builder.Ignore(q => q.IsPracticalCaseQuestion);

        builder.HasOne<Topic>().WithMany().HasForeignKey(q => q.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PracticalCase>().WithMany().HasForeignKey(q => q.PracticalCaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(q => q.Key).IsUnique();
        builder.HasIndex(q => q.TopicId);
        builder.HasIndex(q => q.PracticalCaseId);

        // A question belongs to exactly one owner: a topic or a test practical case.
        builder.ToTable(t => t.HasCheckConstraint("ck_questions_owner", "(topic_id IS NULL) <> (practical_case_id IS NULL)"));

        builder.HasMany(q => q.Options).WithOne().HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(q => q.Options).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}

internal sealed class AnswerOptionConfiguration : IEntityTypeConfiguration<AnswerOption>
{
    public void Configure(EntityTypeBuilder<AnswerOption> builder)
    {
        builder.ToTable("answer_options");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Text).HasMaxLength(Limits.OptionText);
        builder.HasIndex(o => new { o.QuestionId, o.Order }).IsUnique();
    }
}