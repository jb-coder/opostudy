namespace OpoStudy.Contracts.Questions;

/// <summary>A note of the user with the question it belongs to. <paramref name="ContextTitle"/> is the title of the topic, practical case or official exam of the question; <paramref name="TopicId"/> is only set for questions of a topic.</summary>
public sealed record QuestionNoteResponse(
    Guid QuestionId,
    Guid ExamId,
    Guid? TopicId,
    string? ContextTitle,
    string Statement,
    string Text,
    DateTimeOffset UpdatedAt);
