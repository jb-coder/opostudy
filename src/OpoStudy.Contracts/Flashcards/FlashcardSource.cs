using System.Text.Json.Serialization;

namespace OpoStudy.Contracts.Flashcards;

/// <summary>Where the questions of a flashcard deck come from.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FlashcardSource>))]
public enum FlashcardSource
{
    /// <summary>Every question of the topic or the exam, in random order.</summary>
    All,

    /// <summary>Questions due for spaced review today, the most overdue first.</summary>
    Due,

    /// <summary>Questions the user bookmarked, in random order.</summary>
    Bookmarked,
}
