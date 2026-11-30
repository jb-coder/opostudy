using System.Text.Json.Serialization;

namespace OpoStudy.Mobile.Core.Exams;

/// <summary>The JSON shape saved under the <c>exam.selected</c> preference.</summary>
internal sealed record StoredSelectedExam(string UserId, Guid ExamId, string ExamName);

/// <summary>Source-generated JSON metadata for the selected exam (no reflection, trimming-safe).</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(StoredSelectedExam))]
internal sealed partial class SelectedExamJsonContext : JsonSerializerContext;
