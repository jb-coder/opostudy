using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.LegalNorms;

/// <summary>A block of a watched norm whose modification date moved forward.</summary>
public sealed record LegalNormBlockChange(string BlockId, DateOnly UpdatedOn);

/// <summary>
/// A norm cited by the questions (BOE consolidated legislation) whose blocks are watched for modifications.
/// The first index applied is the baseline: it stores the dates without reporting changes.
/// </summary>
public sealed class LegalNorm
{
    private readonly List<LegalNormBlock> _blocks = [];

    private LegalNorm()
    {
        Id = string.Empty;
    }

    /// <summary>BOE identifier of the norm (e.g. <c>BOE-A-2015-10565</c>).</summary>
    public string Id { get; private set; }

    /// <summary>Last <c>fecha_actualizacion</c> of the norm metadata seen by the Worker.</summary>
    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>Last time the Worker checked the norm successfully.</summary>
    public DateTimeOffset? CheckedAt { get; private set; }

    public IReadOnlyCollection<LegalNormBlock> Blocks => _blocks;

    public static LegalNorm Create(string id) =>
        new() { Id = Guard.RequiredText(id, Limits.LegalNormId, "legal_norm.invalid_id") };

    /// <summary>Stores the block dates of the index and returns the blocks modified since the previous index.</summary>
    public IReadOnlyList<LegalNormBlockChange> ApplyIndex(
        DateTimeOffset updatedAt,
        IEnumerable<(string BlockId, DateOnly UpdatedOn)> blocks,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var isBaseline = _blocks.Count == 0;
        var changes = new List<LegalNormBlockChange>();
        foreach (var (blockId, updatedOn) in blocks)
        {
            var existing = _blocks.Find(b => b.BlockId == blockId);
            if (existing is null)
            {
                _blocks.Add(LegalNormBlock.Create(Id, blockId, updatedOn));
            }
            else if (updatedOn > existing.UpdatedOn)
            {
                existing.MoveForward(updatedOn);
                if (!isBaseline)
                {
                    changes.Add(new LegalNormBlockChange(blockId, updatedOn));
                }
            }
        }

        UpdatedAt = updatedAt.ToUniversalTime();
        CheckedAt = now.ToUniversalTime();
        return changes;
    }

    /// <summary>Records a check where the metadata did not change.</summary>
    public void MarkChecked(DateTimeOffset updatedAt, DateTimeOffset now)
    {
        UpdatedAt = updatedAt.ToUniversalTime();
        CheckedAt = now.ToUniversalTime();
    }
}
