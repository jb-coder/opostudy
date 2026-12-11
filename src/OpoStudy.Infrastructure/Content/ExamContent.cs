using OpoStudy.Domain.Exams;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;

namespace OpoStudy.Infrastructure.Content;

/// <summary>An exam with its topics and questions, as read from <c>content/</c>.</summary>
public sealed record ExamContent(
    string Slug,
    string Name,
    string Organization,
    string Group,
    IReadOnlyList<TopicContent> Topics,
    IReadOnlyList<PracticalCaseContent> PracticalCases,
    IReadOnlyList<ExerciseContent>? Exercises = null,
    IReadOnlyList<OfficialExamContent>? OfficialExams = null,
    IReadOnlyList<ReviewSheetContent>? ReviewSheets = null)
{
    /// <summary>The official exams of the exam; empty when the content has none.</summary>
    public IReadOnlyList<OfficialExamContent> OfficialExamItems => OfficialExams ?? [];

    /// <summary>The review sheets of the exam; empty when the content has none.</summary>
    public IReadOnlyList<ReviewSheetContent> ReviewSheetItems => ReviewSheets ?? [];
}

/// <summary>An official exam (exam of a past call) with its questions, as read from <c>official-exams/&lt;slug&gt;.json</c>.</summary>
public sealed record OfficialExamContent(
    string Slug,
    string Title,
    string Organization,
    string CallReference,
    DateOnly HeldOn,
    int DurationMinutes,
    decimal PassScore,
    IReadOnlyList<OfficialExamSource> Sources,
    IReadOnlyList<OfficialExamPart> Parts,
    IReadOnlyList<OfficialExamCase> Cases,
    IReadOnlyList<OfficialExamQuestionContent> Questions);

/// <summary>A question of an official exam: its place in the questionnaire and its texts (the key is <c>official/{slug}/{number:D3}</c>).</summary>
public sealed record OfficialExamQuestionContent(
    int Number,
    int PartNumber,
    bool IsReserve,
    bool IsAnnulled,
    string? CaseCode,
    string? OutdatedNote,
    QuestionContent Question);

/// <summary>An exercise (ejercicio) of the exam: format of a mock exam.</summary>
public sealed record ExerciseContent(
    int Number,
    string Title,
    int QuestionCount,
    int DurationMinutes,
    decimal MaxScore,
    decimal PenaltyRatio,
    IReadOnlyList<string> Sections);

public sealed record TopicContent(
    string Slug,
    int Number,
    string Title,
    string? Section,
    IReadOnlyList<QuestionContent> Questions);

public sealed record QuestionContent(
    string Key,
    string Statement,
    string Explanation,
    string LegalReference,
    IReadOnlyList<AnswerOptionData> Options,
    string? SourceUrl = null,
    DateOnly? SourceVerifiedOn = null);

/// <summary>A problem found in a content file. <see cref="Message"/> is meant for people, hence in Spanish.</summary>
/// <param name="File">Path of the file relative to the content root, with forward slashes.</param>
/// <param name="Path">JSON path of the offending element (e.g. <c>$.questions[3].options</c>).</param>
/// <param name="Message">What is wrong.</param>
public sealed record ContentError(string File, string Path, string Message)
{
    public override string ToString() => $"{File}: {Path}: {Message}";
}

/// <summary>Result of reading the content. <see cref="Exams"/> is empty when there are errors.</summary>
public sealed record ContentReadResult(IReadOnlyList<ExamContent> Exams, IReadOnlyList<ContentError> Errors);

public sealed record PracticalCaseContent(
    string Key,
    string Title,
    string? Section,
    string Statement,
    int EstimatedMinutes,
    IReadOnlyList<PracticalCasePartData> Parts,
    PracticalCaseFormat Format = PracticalCaseFormat.Developed,
    IReadOnlyList<QuestionContent>? Questions = null)
{
    /// <summary>The questions of a test case, in file (and key) order; empty for a developed case.</summary>
    public IReadOnlyList<QuestionContent> TestQuestions => Questions ?? [];
}

/// <summary>A review sheet (ficha de repaso) as read from <c>review-sheets/&lt;slug&gt;.json</c>; <see cref="TopicSlug"/> is the slug of its topic.</summary>
public sealed record ReviewSheetContent(
    string Slug,
    string TopicSlug,
    string Title,
    IReadOnlyList<string> Sources,
    DateOnly SourceVerifiedOn,
    IReadOnlyList<ReviewSheetSection> Sections);
