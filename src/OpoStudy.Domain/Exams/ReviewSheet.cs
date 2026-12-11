using System.Text.RegularExpressions;

using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Exams;

/// <summary>A row of a review sheet table: its cells (one per column) and the article it comes from.</summary>
public sealed record ReviewSheetRow(IReadOnlyList<string> Cells, string Reference);

/// <summary>A table of a review sheet: a title, 2 to 4 columns, its rows and an optional note.</summary>
public sealed record ReviewSheetSection(string Title, IReadOnlyList<string> Columns, IReadOnlyList<ReviewSheetRow> Rows, string? Note);

/// <summary>
/// A review sheet (ficha de repaso): quick-reference tables with deadlines, bodies, majorities and figures of a topic.
/// Every row cites its article. Texts are stored as given: surrounding whitespace is a content error, not trimmed.
/// </summary>
public sealed partial class ReviewSheet
{
    public const int MinSlugLength = 3;
    public const int MaxSlugLength = 80;
    public const int MaxTitleLength = 120;
    public const int MaxSources = 5;
    public const int MaxSections = 10;
    public const int MinColumns = 2;
    public const int MaxColumns = 4;
    public const int MaxColumnLength = 40;
    public const int MaxRows = 40;
    public const int MaxCellLength = 300;
    public const int MaxReferenceLength = 120;
    public const int MaxNoteLength = 500;

    private const string BoePrefix = "https://www.boe.es/";

    private ReviewSheet()
    {
        Slug = Title = string.Empty;
        Sources = [];
        Sections = [];
    }

    public Guid Id { get; private set; }
    public Guid ExamId { get; private set; }
    public Guid TopicId { get; private set; }
    public string Slug { get; private set; }
    public string Title { get; private set; }

    /// <summary>BOE links (<c>https://www.boe.es/</c>) of the texts the sheet was checked against.</summary>
    public IReadOnlyList<string> Sources { get; private set; }

    /// <summary>Day the sheet was last checked against its sources.</summary>
    public DateOnly SourceVerifiedOn { get; private set; }

    public IReadOnlyList<ReviewSheetSection> Sections { get; private set; }

    public static ReviewSheet Create(
        Guid examId,
        Guid topicId,
        string slug,
        string title,
        IReadOnlyList<string> sources,
        DateOnly sourceVerifiedOn,
        IReadOnlyList<ReviewSheetSection> sections)
    {
        var sheet = new ReviewSheet
        {
            Id = Guid.CreateVersion7(),
            ExamId = examId,
            Slug = ValidateSlug(slug),
        };
        sheet.Update(topicId, title, sources, sourceVerifiedOn, sections);
        return sheet;
    }

    public void Update(
        Guid topicId,
        string title,
        IReadOnlyList<string> sources,
        DateOnly sourceVerifiedOn,
        IReadOnlyList<ReviewSheetSection> sections)
    {
        // Validate everything first so a failure leaves the entity untouched.
        var validTitle = ValidateText(title, MaxTitleLength, "review_sheet.invalid_title", "El título");
        var validSources = ValidateSources(sources);
        var validSections = ValidateSections(sections);

        TopicId = topicId;
        Title = validTitle;
        Sources = validSources;
        SourceVerifiedOn = sourceVerifiedOn;
        Sections = validSections;
    }

    /// <summary>True when the details (everything but the id and the slug) are the same as the given ones.</summary>
    public bool HasSameDetailsAs(Guid topicId, string title, IReadOnlyList<string> sources, DateOnly sourceVerifiedOn, IReadOnlyList<ReviewSheetSection> sections) =>
        TopicId == topicId
        && Title == title
        && SourceVerifiedOn == sourceVerifiedOn
        && Sources.SequenceEqual(sources, StringComparer.Ordinal)
        && Sections.Count == sections.Count
        && !Sections.Where((s, i) => !SameSection(s, sections[i])).Any();

    private static bool SameSection(ReviewSheetSection a, ReviewSheetSection b) =>
        a.Title == b.Title
        && a.Note == b.Note
        && a.Columns.SequenceEqual(b.Columns, StringComparer.Ordinal)
        && a.Rows.Count == b.Rows.Count
        && !a.Rows.Where((r, i) => r.Reference != b.Rows[i].Reference || !r.Cells.SequenceEqual(b.Rows[i].Cells, StringComparer.Ordinal)).Any();

    private static string ValidateSlug(string? slug)
    {
        if (slug is null || slug.Length is < MinSlugLength or > MaxSlugLength || !SlugRegex().IsMatch(slug))
        {
            throw new DomainRuleException(
                "review_sheet.invalid_slug",
                $"El slug debe estar en kebab-case (minúsculas, números y guiones) y tener entre {MinSlugLength} y {MaxSlugLength} caracteres.");
        }

        return slug;
    }

    /// <summary>Non-empty text of at most <paramref name="maxLength"/> characters without surrounding whitespace.</summary>
    private static string ValidateText(string? value, int maxLength, string code, string what)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainRuleException(code, $"{what} no puede estar vacío.");
        }

        if (value.Length > maxLength)
        {
            throw new DomainRuleException(code, $"{what} supera los {maxLength} caracteres.");
        }

        if (value.Trim() != value)
        {
            throw new DomainRuleException(code, $"{what} tiene espacios al principio o al final.");
        }

        return value;
    }

    private static IReadOnlyList<string> ValidateSources(IReadOnlyList<string>? sources)
    {
        if (sources is null || sources.Count is < 1 or > MaxSources)
        {
            throw new DomainRuleException("review_sheet.invalid_sources", $"Una ficha tiene entre 1 y {MaxSources} fuentes.");
        }

        foreach (var source in sources)
        {
            if (source is null
                || source.Length > Limits.SourceUrl
                || !source.StartsWith(BoePrefix, StringComparison.Ordinal)
                || !Uri.TryCreate(source, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || uri.Host != "www.boe.es"
                || !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new DomainRuleException("review_sheet.invalid_sources", $"Las fuentes deben ser URL que empiecen por {BoePrefix}.");
            }
        }

        if (sources.Distinct(StringComparer.Ordinal).Count() != sources.Count)
        {
            throw new DomainRuleException("review_sheet.invalid_sources", "Las fuentes no pueden repetirse.");
        }

        return [.. sources];
    }

    private static IReadOnlyList<ReviewSheetSection> ValidateSections(IReadOnlyList<ReviewSheetSection>? sections)
    {
        if (sections is null || sections.Count is < 1 or > MaxSections)
        {
            throw new DomainRuleException("review_sheet.invalid_sections", $"Una ficha tiene entre 1 y {MaxSections} secciones.");
        }

        return [.. sections.Select(ValidateSection)];
    }

    private static ReviewSheetSection ValidateSection(ReviewSheetSection? section)
    {
        if (section is null)
        {
            throw new DomainRuleException("review_sheet.invalid_sections", "Una sección no puede ser nula.");
        }

        var title = ValidateText(section.Title, MaxTitleLength, "review_sheet.invalid_section_title", "El título de la sección");
        var columns = ValidateColumns(section.Columns);
        if (section.Rows is null || section.Rows.Count is < 1 or > MaxRows)
        {
            throw new DomainRuleException("review_sheet.invalid_rows", $"Una sección tiene entre 1 y {MaxRows} filas.");
        }

        var rows = section.Rows.Select(r => ValidateRow(r, columns.Count)).ToList();
        string? note = null;
        if (section.Note is not null)
        {
            note = ValidateText(section.Note, MaxNoteLength, "review_sheet.invalid_note", "La nota");
        }

        return new ReviewSheetSection(title, columns, rows, note);
    }

    private static List<string> ValidateColumns(IReadOnlyList<string>? columns)
    {
        if (columns is null || columns.Count is < MinColumns or > MaxColumns)
        {
            throw new DomainRuleException("review_sheet.invalid_columns", $"Una sección tiene entre {MinColumns} y {MaxColumns} columnas.");
        }

        var valid = columns.Select(c => ValidateText(c, MaxColumnLength, "review_sheet.invalid_columns", "El nombre de la columna")).ToList();
        if (valid.Distinct(StringComparer.Ordinal).Count() != valid.Count)
        {
            throw new DomainRuleException("review_sheet.invalid_columns", "Las columnas de una sección no pueden repetirse.");
        }

        return valid;
    }

    private static ReviewSheetRow ValidateRow(ReviewSheetRow? row, int columnCount)
    {
        if (row is null || row.Cells is null || row.Cells.Count != columnCount)
        {
            throw new DomainRuleException("review_sheet.invalid_cells", $"Cada fila debe tener {columnCount} celdas, una por columna.");
        }

        var cells = row.Cells.Select(c => ValidateText(c, MaxCellLength, "review_sheet.invalid_cells", "La celda")).ToList();
        var reference = ValidateText(row.Reference, MaxReferenceLength, "review_sheet.invalid_reference", "La referencia");
        return new ReviewSheetRow(cells, reference);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugRegex();
}
