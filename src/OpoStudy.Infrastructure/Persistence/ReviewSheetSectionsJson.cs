using System.Text.Json;

using OpoStudy.Domain.Exams;

namespace OpoStudy.Infrastructure.Persistence;

/// <summary>
/// JSON format of the <c>review_sheets.sections</c> jsonb column. The Domain records are serialized directly,
/// so their property names are part of the stored format.
/// </summary>
public static class ReviewSheetSectionsJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<ReviewSheetSection> sections) =>
        JsonSerializer.Serialize(sections, Options);

    public static List<ReviewSheetSection> Deserialize(string json) =>
        JsonSerializer.Deserialize<List<ReviewSheetSection>>(json, Options)!;
}