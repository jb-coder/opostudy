using OpoStudy.Contracts.Progress;

namespace OpoStudy.Contracts.Flashcards;

/// <summary>Progress after rating a flashcard: the daily progress and the XP earned.</summary>
public sealed record FlashcardReviewResponse(DailyProgressResponse Daily, XpGainResponse Xp);
