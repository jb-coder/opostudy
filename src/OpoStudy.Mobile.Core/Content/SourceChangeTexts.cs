using System.Globalization;

using OpoStudy.Mobile.Core.MockExams;

namespace OpoStudy.Mobile.Core.Content;

/// <summary>Texts of the notice shown when the norm cited by a question changed and the question is under review.</summary>
public static class SourceChangeTexts
{
    public static string Notice(DateOnly changedOn) =>
        string.Create(MockExamTexts.Culture, $"Esta norma se modificó el {changedOn.ToString("dd/MM/yyyy", MockExamTexts.Culture)} y la pregunta está en revisión.");

    /// <summary>The notice of a question, or <c>null</c> when it is not under review.</summary>
    public static string? NoticeOrNull(DateOnly? changedOn) => changedOn is { } date ? Notice(date) : null;
}
