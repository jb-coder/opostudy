namespace OpoStudy.Contracts.Flashcards;

/// <summary>A flashcard deck. <paramref name="ExcludedCount"/> is the number of questions discarded as not eligible among the candidates scanned (a bounded sample of the filter, so exact only when they all fit), before trimming to <c>count</c>.</summary>
public sealed record FlashcardDeckResponse(IReadOnlyList<FlashcardResponse> Cards, int ExcludedCount);
