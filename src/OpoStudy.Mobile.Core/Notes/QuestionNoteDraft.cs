namespace OpoStudy.Mobile.Core.Notes;

/// <summary>
/// What the note editor and the store need to know about the question a note belongs to.
/// <paramref name="TopicId"/> and <paramref name="ContextTitle"/> may be <c>null</c>: the store then completes them from the offline copy of the exam.
/// </summary>
public sealed record QuestionNoteDraft(Guid QuestionId, Guid ExamId, Guid? TopicId, string? ContextTitle, string Statement);
