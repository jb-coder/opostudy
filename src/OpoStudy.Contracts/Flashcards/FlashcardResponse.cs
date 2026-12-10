namespace OpoStudy.Contracts.Flashcards;

/// <summary>A flashcard: the statement on the front and the text of the correct option (<paramref name="Answer"/>) on the back.</summary>
public sealed record FlashcardResponse(
    Guid QuestionId,
    Guid TopicId,
    string TopicName,
    string Statement,
    string Answer,
    string? Explanation,
    string? LegalReference,
    string? SourceUrl);
