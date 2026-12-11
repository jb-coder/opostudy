namespace OpoStudy.Contracts.Offline;

/// <summary>A review sheet (ficha de repaso): quick-reference tables of a topic, each row citing its article.</summary>
/// <param name="Id">Id of the sheet.</param>
/// <param name="TopicId">Topic the sheet belongs to.</param>
/// <param name="TopicNumber">Number of that topic, to group and order the sheets.</param>
/// <param name="Slug">Stable name of the sheet.</param>
/// <param name="Title">Title of the sheet.</param>
/// <param name="Sources">BOE links the sheet was checked against.</param>
/// <param name="SourceVerifiedOn">Day the sheet was last checked against its sources.</param>
/// <param name="Sections">The tables.</param>
public sealed record ReviewSheetResponse(
    Guid Id,
    Guid TopicId,
    int TopicNumber,
    string Slug,
    string Title,
    IReadOnlyList<string> Sources,
    DateOnly SourceVerifiedOn,
    IReadOnlyList<ReviewSheetSectionResponse> Sections);

/// <summary>A table of a review sheet.</summary>
/// <param name="Title">Title of the table.</param>
/// <param name="Columns">Column names; the first one names the row.</param>
/// <param name="Rows">The rows.</param>
/// <param name="Note">Optional text under the table.</param>
public sealed record ReviewSheetSectionResponse(
    string Title,
    IReadOnlyList<string> Columns,
    IReadOnlyList<ReviewSheetRowResponse> Rows,
    string? Note);

/// <summary>A row of a review sheet table.</summary>
/// <param name="Cells">One cell per column.</param>
/// <param name="Reference">Article the row comes from (e.g. "Art. 21.3 LPAC").</param>
public sealed record ReviewSheetRowResponse(IReadOnlyList<string> Cells, string Reference);
