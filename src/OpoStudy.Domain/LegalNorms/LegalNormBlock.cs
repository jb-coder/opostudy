using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.LegalNorms;

/// <summary>A block (article, section…) of a watched norm with the date of its last modification.</summary>
public sealed class LegalNormBlock
{
    private LegalNormBlock()
    {
        NormId = BlockId = string.Empty;
    }

    public string NormId { get; private set; }
    public string BlockId { get; private set; }
    public DateOnly UpdatedOn { get; private set; }

    internal static LegalNormBlock Create(string normId, string blockId, DateOnly updatedOn) => new()
    {
        NormId = normId,
        BlockId = Guard.RequiredText(blockId, Limits.LegalNormBlockId, "legal_norm.invalid_block_id"),
        UpdatedOn = updatedOn,
    };

    internal void MoveForward(DateOnly updatedOn) => UpdatedOn = updatedOn;
}
