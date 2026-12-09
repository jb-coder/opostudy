using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.StudyPlans;
using OpoStudy.Domain.Users;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class ExamDateConfiguration : IEntityTypeConfiguration<ExamDate>
{
    public void Configure(EntityTypeBuilder<ExamDate> builder)
    {
        builder.ToTable("exam_dates");
        builder.HasKey(d => new { d.UserId, d.ExamId }).HasName(DbConstraintNames.ExamDatesPrimaryKey);
        builder.Property(d => d.Date).HasColumnType("date");

        // Deleting an account or an exam deletes its dates (GDPR).
        builder.HasOne<User>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Exam>().WithMany().HasForeignKey(d => d.ExamId).OnDelete(DeleteBehavior.Cascade);
    }
}
