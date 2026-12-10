namespace OpoStudy.Mobile.Core.Notes;

/// <summary>A note of the signed-in user as stored in the app, with the question it belongs to.</summary>
public sealed record LocalQuestionNote(
    Guid QuestionId,
    Guid ExamId,
    Guid? TopicId,
    string? ContextTitle,
    string Statement,
    string Text,
    DateTimeOffset UpdatedAt)
{
    /// <summary>The draft to open the editor on this note.</summary>
    public QuestionNoteDraft ToDraft() => new(QuestionId, ExamId, TopicId, ContextTitle, Statement);
}
