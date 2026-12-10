using System.Text.Json;

using OpoStudy.Contracts.Flashcards;
using OpoStudy.Mobile.Core.Api;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class FlashcardContractsTests
{
    [Fact]
    public void Deserialize_DeckJson_MapsCardsAndExcludedCount()
    {
        const string json = """
            {"cards":[{"questionId":"11111111-1111-1111-1111-111111111111","topicId":"22222222-2222-2222-2222-222222222222",
            "topicName":"Tema 1","statement":"¿Plazo?","answer":"Un mes","explanation":null,"legalReference":"art. 1","sourceUrl":null}],
            "excludedCount":2}
            """;

        var deck = JsonSerializer.Deserialize(json, ApiJsonContext.Default.FlashcardDeckResponse);

        deck.ShouldNotBeNull();
        deck.ExcludedCount.ShouldBe(2);
        deck.Cards.Single().Answer.ShouldBe("Un mes");
        deck.Cards.Single().Explanation.ShouldBeNull();
    }

    [Fact]
    public void Serialize_ReviewRequest_UsesCamelCase()
    {
        var json = JsonSerializer.Serialize(
            new FlashcardReviewRequest(Guid.Parse("11111111-1111-1111-1111-111111111111"), true),
            ApiJsonContext.Default.FlashcardReviewRequest);

        json.ShouldBe("""{"questionId":"11111111-1111-1111-1111-111111111111","knew":true}""");
    }

    [Fact]
    public void Deserialize_ReviewResponseJson_MapsProgress()
    {
        const string json = """
            {"daily":{"answeredToday":5,"dailyGoal":10,"goalMetNow":false,"currentStreak":1},
            "xp":{"gained":2,"bonus":0,"totalXp":12,"level":1,"leveledUp":false}}
            """;

        var response = JsonSerializer.Deserialize(json, ApiJsonContext.Default.FlashcardReviewResponse);

        response.ShouldNotBeNull();
        response.Xp.Gained.ShouldBe(2);
        response.Daily.AnsweredToday.ShouldBe(5);
    }
}
