namespace OpoStudy.Contracts.Flashcards;

/// <summary>A flashcard deck. <paramref name="ExcludedCount"/> is the number of questions discarded as not eligible among the candidates scanned (scanning is capped, so it is exact only when all the candidates were scanned), before trimming to <c>count</c>.</summary>
public sealed record FlashcardDeckResponse(IReadOnlyList<FlashcardResponse> Cards, int ExcludedCount);
