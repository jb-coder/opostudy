using OpoStudy.Domain.Exams;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests;

// These tests pin the stored format of review_sheets.sections. If one fails because a property of
// ReviewSheetSection/ReviewSheetRow was renamed or reshaped, the rows already stored in the database
// no longer match: ship a data migration for them instead of just updating the expected JSON.
// Non-ASCII characters are stored as \uXXXX escapes (default encoder), which Postgres jsonb reads back as the same text.
public sealed class ReviewSheetSectionsJsonTests
{
    private const string StoredJson =
        """[{"title":"Plazos","columns":["Tr\u00E1mite","Plazo"],"rows":[{"cells":["Recurso de alzada","1 mes"],"reference":"art. 122 LPAC"}],"note":"D\u00EDas h\u00E1biles."},""" +
        """{"title":"Sin nota","columns":["A","B"],"rows":[{"cells":["x","y"],"reference":"art. 1"}],"note":null}]""";

    private static List<ReviewSheetSection> Sections() =>
    [
        new("Plazos", ["Trámite", "Plazo"], [new(["Recurso de alzada", "1 mes"], "art. 122 LPAC")], "Días hábiles."),
        new("Sin nota", ["A", "B"], [new(["x", "y"], "art. 1")], null),
    ];

    [Fact]
    public void Serialize_SectionsWithRowsAndNotes_WritesCurrentStoredFormat()
    {
        ReviewSheetSectionsJson.Serialize(Sections()).ShouldBe(StoredJson);
    }

    [Fact]
    public void Deserialize_CurrentStoredFormat_ReturnsExpectedSections()
    {
        var sections = ReviewSheetSectionsJson.Deserialize(StoredJson);

        sections.Count.ShouldBe(2);
        sections[0].Title.ShouldBe("Plazos");
        sections[0].Columns.ShouldBe(["Trámite", "Plazo"]);
        sections[0].Rows.Count.ShouldBe(1);
        sections[0].Rows[0].Cells.ShouldBe(["Recurso de alzada", "1 mes"]);
        sections[0].Rows[0].Reference.ShouldBe("art. 122 LPAC");
        sections[0].Note.ShouldBe("Días hábiles.");
        sections[1].Title.ShouldBe("Sin nota");
        sections[1].Note.ShouldBeNull();
    }
}