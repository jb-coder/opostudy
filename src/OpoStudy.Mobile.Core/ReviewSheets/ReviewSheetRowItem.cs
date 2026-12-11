using OpoStudy.Contracts.Offline;

namespace OpoStudy.Mobile.Core.ReviewSheets;

/// <summary>A (column, value) pair of a row of a review sheet.</summary>
public sealed record ReviewSheetDetail(string Column, string Value)
{
    /// <summary>"Plazo: 10 días", as shown under the heading.</summary>
    public string Text => $"{Column}: {Value}";
}

/// <summary>
/// A row of a review sheet table, shown as a card: the first cell is the heading and the other cells follow as "column: value".
/// </summary>
/// <param name="Heading">First cell of the row (the step, the body or the agreement).</param>
/// <param name="Details">The other cells with the name of their column.</param>
/// <param name="Reference">Article the row comes from.</param>
/// <param name="Description">Text for the screen reader: "Trámite: …. Plazo: …. Fuente: …."</param>
public sealed record ReviewSheetRowItem(string Heading, IReadOnlyList<ReviewSheetDetail> Details, string Reference, string Description)
{
    /// <summary>Builds the item of a row. Cells beyond the columns (or columns beyond the cells) are ignored.</summary>
    public static ReviewSheetRowItem From(IReadOnlyList<string> columns, ReviewSheetRowResponse row)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(row);

        var count = Math.Min(columns.Count, row.Cells.Count);
        var details = new List<ReviewSheetDetail>();
        for (var i = 1; i < count; i++)
        {
            details.Add(new ReviewSheetDetail(columns[i], row.Cells[i]));
        }

        var parts = new List<string>();
        for (var i = 0; i < count; i++)
        {
            parts.Add($"{columns[i]}: {row.Cells[i]}.");
        }

        parts.Add($"Fuente: {row.Reference}.");
        return new ReviewSheetRowItem(count > 0 ? row.Cells[0] : string.Empty, details, row.Reference, string.Join(' ', parts));
    }
}

/// <summary>A table of a review sheet with its rows as cards.</summary>
public sealed record ReviewSheetSectionItem(string Title, string? Note, IReadOnlyList<ReviewSheetRowItem> Rows)
{
    public bool HasNote => !string.IsNullOrEmpty(Note);

    public static ReviewSheetSectionItem From(ReviewSheetSectionResponse section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return new ReviewSheetSectionItem(section.Title, section.Note, [.. section.Rows.Select(r => ReviewSheetRowItem.From(section.Columns, r))]);
    }
}
