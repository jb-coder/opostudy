namespace OpoStudy.Contracts.Flashcards;

/// <summary>A flashcard deck. <paramref name="ExcludedCount"/> is the number of questions of the filter discarded as not eligible, before trimming to <c>count</c>.</summary>
public sealed record FlashcardDeckResponse(IReadOnlyList<FlashcardResponse> Cards, int ExcludedCount);
