using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Users;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class QuestionNoteConfiguration : IEntityTypeConfiguration<QuestionNote>
{
    public void Configure(EntityTypeBuilder<QuestionNote> builder)
    {
        builder.ToTable("question_notes");
        builder.HasKey(n => new { n.UserId, n.QuestionId }).HasName(DbConstraintNames.QuestionNotesPrimaryKey);
        builder.Property(n => n.Text).HasMaxLength(QuestionNote.MaxTextLength).IsRequired();

        // Deleting an account (GDPR) or a question deletes its notes.
        builder.HasOne<User>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Question>().WithMany().HasForeignKey(n => n.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}
