namespace OpoStudy.Contracts.Flashcards;

/// <summary>The self-assessment of a flashcard: <paramref name="Knew"/> is "I knew it".</summary>
public sealed record FlashcardReviewRequest(Guid QuestionId, bool Knew);
