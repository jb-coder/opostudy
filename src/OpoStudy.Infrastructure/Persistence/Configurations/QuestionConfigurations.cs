using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using NpgsqlTypes;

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
        builder.Property(q => q.SourceUrl).HasMaxLength(Limits.SourceUrl);
        builder.Property(q => q.SourceVerifiedOn).HasColumnType("date");
        builder.Property(q => q.SourceChangedOn).HasColumnType("date");
        builder.Ignore(q => q.CorrectOption);

        // Full-text search column (spec 0071): shadow property, so the domain does not depend on Npgsql.
        builder.Property<NpgsqlTsVector>(DbConstraintNames.SearchVectorProperty)
            .HasColumnName("search_vector")
            .HasComputedColumnSql(
                "setweight(to_tsvector('es_unaccent', statement), 'A') || setweight(to_tsvector('es_unaccent', coalesce(explanation, '')), 'C')",
                stored: true);
        builder.HasIndex(DbConstraintNames.SearchVectorProperty)
            .HasMethod("gin")
            .HasDatabaseName(DbConstraintNames.QuestionsSearchVectorIndex);

        builder.Ignore(q => q.IsPracticalCaseQuestion);
        builder.Ignore(q => q.IsOfficialExamQuestion);

        builder.HasOne<Topic>().WithMany().HasForeignKey(q => q.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PracticalCase>().WithMany().HasForeignKey(q => q.PracticalCaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OfficialExam>().WithMany().HasForeignKey(q => q.OfficialExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(q => q.Key).IsUnique();
        builder.HasIndex(q => q.TopicId);
        builder.HasIndex(q => q.PracticalCaseId);
        builder.HasIndex(q => q.OfficialExamId);
        builder.HasIndex(q => q.SourceChangedOn)
            .HasDatabaseName(DbConstraintNames.QuestionsSourceChangedIndex)
            .HasFilter("source_changed_on IS NOT NULL");

        // A question belongs to exactly one owner: a topic, a test practical case or an official exam.
        builder.ToTable(t => t.HasCheckConstraint("ck_questions_owner", "num_nonnulls(topic_id, practical_case_id, official_exam_id) = 1"));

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
        builder.Property<NpgsqlTsVector>(DbConstraintNames.SearchVectorProperty)
            .HasColumnName("search_vector")
            .HasComputedColumnSql("to_tsvector('es_unaccent', text)", stored: true);
        builder.HasIndex(DbConstraintNames.SearchVectorProperty)
            .HasMethod("gin")
            .HasDatabaseName(DbConstraintNames.AnswerOptionsSearchVectorIndex);
        builder.HasIndex(o => new { o.QuestionId, o.Order }).IsUnique();
    }
}