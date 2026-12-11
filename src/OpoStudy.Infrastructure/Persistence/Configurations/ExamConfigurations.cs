using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("exams");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Slug).HasMaxLength(Limits.Slug);
        builder.Property(e => e.Name).HasMaxLength(Limits.Name);
        builder.Property(e => e.Organization).HasMaxLength(Limits.Name);
        builder.Property(e => e.Group).HasMaxLength(Limits.Group);
        builder.HasIndex(e => e.Slug).IsUnique();
    }
}

internal sealed class ExamExerciseConfiguration : IEntityTypeConfiguration<ExamExercise>
{
    public void Configure(EntityTypeBuilder<ExamExercise> builder)
    {
        builder.ToTable("exam_exercises");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Title).HasMaxLength(Limits.Name);
        builder.Property(e => e.MaxScore).HasPrecision(5, 2);
        builder.Property(e => e.PenaltyRatio).HasPrecision(3, 2);
        builder.Property(e => e.Sections).HasColumnType("text[]");
        builder.Ignore(e => e.DefaultPassScore);

        builder.HasOne<Exam>().WithMany().HasForeignKey(e => e.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.ExamId, e.Number }).IsUnique();
    }
}

internal sealed class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("topics");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Slug).HasMaxLength(Limits.Slug);
        builder.Property(t => t.Title).HasMaxLength(Limits.Name);
        builder.Property(t => t.Section).HasMaxLength(Limits.Name);

        builder.HasOne<Exam>().WithMany().HasForeignKey(t => t.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => new { t.ExamId, t.Slug }).IsUnique();
        builder.HasIndex(t => new { t.ExamId, t.Number }).IsUnique();
    }
}

internal sealed class ReviewSheetConfiguration : IEntityTypeConfiguration<ReviewSheet>
{
    private static readonly JsonSerializerOptions SectionsJson = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<ReviewSheet> builder)
    {
        builder.ToTable("review_sheets");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Slug).HasMaxLength(ReviewSheet.MaxSlugLength);
        builder.Property(s => s.Title).HasMaxLength(ReviewSheet.MaxTitleLength);
        builder.Property(s => s.Sources).HasColumnType("text[]");
        builder.Property(s => s.SourceVerifiedOn).HasColumnType("date");

        // The sections, with their rows, live in a single jsonb column: they are only ever read and written as a whole.
        builder.Property(s => s.Sections)
            .HasColumnType("jsonb")
            .HasConversion(
                sections => JsonSerializer.Serialize(sections, SectionsJson),
                json => JsonSerializer.Deserialize<List<ReviewSheetSection>>(json, SectionsJson)!,
                new ValueComparer<IReadOnlyList<ReviewSheetSection>>(
                    (a, b) => JsonSerializer.Serialize(a, SectionsJson) == JsonSerializer.Serialize(b, SectionsJson),
                    sections => JsonSerializer.Serialize(sections, SectionsJson).GetHashCode(StringComparison.Ordinal),
                    sections => JsonSerializer.Deserialize<List<ReviewSheetSection>>(JsonSerializer.Serialize(sections, SectionsJson), SectionsJson)!));

        builder.HasOne<Exam>().WithMany().HasForeignKey(s => s.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Topic>().WithMany().HasForeignKey(s => s.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.ExamId, s.Slug }).IsUnique();
        builder.HasIndex(s => s.TopicId);
    }
}
