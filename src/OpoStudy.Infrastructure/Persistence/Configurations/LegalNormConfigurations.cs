using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.LegalNorms;

namespace OpoStudy.Infrastructure.Persistence.Configurations;

internal sealed class LegalNormConfiguration : IEntityTypeConfiguration<LegalNorm>
{
    public void Configure(EntityTypeBuilder<LegalNorm> builder)
    {
        builder.ToTable("legal_norms");
        builder.HasKey(n => n.Id).HasName(DbConstraintNames.LegalNormsPrimaryKey);
        builder.Property(n => n.Id).HasMaxLength(Limits.LegalNormId).ValueGeneratedNever();

        builder.HasMany(n => n.Blocks).WithOne().HasForeignKey(b => b.NormId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(n => n.Blocks).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class LegalNormBlockConfiguration : IEntityTypeConfiguration<LegalNormBlock>
{
    public void Configure(EntityTypeBuilder<LegalNormBlock> builder)
    {
        builder.ToTable("legal_norm_blocks");
        builder.HasKey(b => new { b.NormId, b.BlockId }).HasName(DbConstraintNames.LegalNormBlocksPrimaryKey);
        builder.Property(b => b.NormId).HasMaxLength(Limits.LegalNormId);
        builder.Property(b => b.BlockId).HasMaxLength(Limits.LegalNormBlockId);
        builder.Property(b => b.UpdatedOn).HasColumnType("date");
    }
}
