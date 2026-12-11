using System.Text.Json.Serialization;

namespace OpoStudy.Infrastructure.Content;

// Shapes of the JSON files. Deserialized with required members and unmapped members disallowed.

internal sealed class ExamFile
{
    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Organization { get; init; }
    public required string Group { get; init; }
    public required IReadOnlyList<ExamFileTopic> Topics { get; init; }
    public IReadOnlyList<ExamFileExercise>? Exercises { get; init; }
}

internal sealed class ExamFileExercise
{
    public required int Number { get; init; }
    public required string Title { get; init; }
    public required int QuestionCount { get; init; }
    public required int DurationMinutes { get; init; }
    public required decimal MaxScore { get; init; }
    public required decimal PenaltyRatio { get; init; }
    public required IReadOnlyList<string> Sections { get; init; }
}

internal sealed class ExamFileTopic
{
    public required string Slug { get; init; }
    public required int Number { get; init; }
    public required string Title { get; init; }
    public string? Section { get; init; }
}

internal sealed class TopicFile
{
    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public required string Topic { get; init; }
    public required IReadOnlyList<TopicFileQuestion> Questions { get; init; }
}

internal sealed class TopicFileQuestion
{
    public required string Key { get; init; }
    public required string Statement { get; init; }
    public required IReadOnlyList<TopicFileOption> Options { get; init; }
    public required string Explanation { get; init; }
    public required string LegalReference { get; init; }
    public string? SourceUrl { get; init; }
    public DateOnly? SourceVerifiedOn { get; init; }
}

internal sealed class TopicFileOption
{
    public required string Text { get; init; }
    public required bool IsCorrect { get; init; }
}

internal sealed class OfficialExamFile
{
    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public required string Slug { get; init; }
    public required string Title { get; init; }
    public required string Organization { get; init; }
    public required string CallReference { get; init; }
    public required DateOnly HeldOn { get; init; }
    public required int DurationMinutes { get; init; }
    public required decimal PassScore { get; init; }
    public required IReadOnlyList<OfficialExamFileSource> Sources { get; init; }
    public required IReadOnlyList<OfficialExamFilePart> Parts { get; init; }
    public IReadOnlyList<OfficialExamFileCase>? Cases { get; init; }
    public required IReadOnlyList<OfficialExamFileQuestion> Questions { get; init; }
}

internal sealed class OfficialExamFileSource
{
    public required string Label { get; init; }
    public required string Url { get; init; }
}

internal sealed class OfficialExamFilePart
{
    public required int Number { get; init; }
    public required string Title { get; init; }
    public required int OrdinaryCount { get; init; }
    public required decimal MaxScore { get; init; }
    public decimal? PassScore { get; init; }
    public required int PenaltyDivisor { get; init; }
}

internal sealed class OfficialExamFileCase
{
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string Statement { get; init; }
}

internal sealed class OfficialExamFileQuestion
{
    public required int Number { get; init; }
    public required int Part { get; init; }
    public required bool Reserve { get; init; }
    public required bool Annulled { get; init; }
    public string? Case { get; init; }
    public required string Statement { get; init; }
    public required IReadOnlyList<TopicFileOption> Options { get; init; }
    public required string Explanation { get; init; }
    public required string LegalReference { get; init; }
    public string? SourceUrl { get; init; }
    public DateOnly? SourceVerifiedOn { get; init; }
    public string? OutdatedNote { get; init; }
}

internal sealed class PracticalCaseFile
{
    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public required string Key { get; init; }
    public required string Title { get; init; }
    public string? Section { get; init; }
    public required string Statement { get; init; }
    public required int EstimatedMinutes { get; init; }

    /// <summary>Parts of a developed case; exactly one of <see cref="Parts"/> and <see cref="Questions"/> is present.</summary>
    public IReadOnlyList<PracticalCaseFilePart>? Parts { get; init; }

    /// <summary>Questions of a test case.</summary>
    public IReadOnlyList<TopicFileQuestion>? Questions { get; init; }
}

internal sealed class PracticalCaseFilePart
{
    public required string Statement { get; init; }
    public required string ModelAnswer { get; init; }
    public required IReadOnlyList<PracticalCaseFileCriterion> Criteria { get; init; }
}

internal sealed class PracticalCaseFileCriterion
{
    public required string Description { get; init; }
    public required int Points { get; init; }
}


internal sealed class ReviewSheetFile
{
    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public required string Slug { get; init; }
    public required string Topic { get; init; }
    public required string Title { get; init; }
    public required IReadOnlyList<string> Sources { get; init; }
    public required DateOnly SourceVerifiedOn { get; init; }
    public required IReadOnlyList<ReviewSheetFileSection> Sections { get; init; }
}

internal sealed class ReviewSheetFileSection
{
    public required string Title { get; init; }
    public required IReadOnlyList<string> Columns { get; init; }
    public required IReadOnlyList<ReviewSheetFileRow> Rows { get; init; }
    public string? Note { get; init; }
}

internal sealed class ReviewSheetFileRow
{
    public required IReadOnlyList<string> Cells { get; init; }
    public required string Reference { get; init; }
}
