using System.Text.Json;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Search;

public sealed class QuestionSearchContractsTests
{
    private static readonly DateTimeOffset At = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void QuestionSearchResponse_RoundTripsThroughTheJsonContext()
    {
        var option = new QuestionSearchOptionResponse(Guid.NewGuid(), "Opción", true);
        var result = new QuestionSearchResultResponse(Guid.NewGuid(), Guid.NewGuid(), 3, "Título", "¿Qué?", [option], "Porque", "Art. 1", null);
        var json = JsonSerializer.Serialize(new QuestionSearchResponse([result], true), ApiJsonContext.Default.QuestionSearchResponse);

        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.QuestionSearchResponse)!;

        back.HasMore.ShouldBeTrue();
        var item = back.Results.ShouldHaveSingleItem();
        item.QuestionId.ShouldBe(result.QuestionId);
        item.TopicNumber.ShouldBe(3);
        item.Explanation.ShouldBe("Porque");
        item.SourceUrl.ShouldBeNull();
        item.Options.ShouldHaveSingleItem().IsCorrect.ShouldBeTrue();
    }

    [Fact]
    public void CreateQuizRequest_WithQuestionIds_SerializesThem()
    {
        var id = Guid.NewGuid();
        var json = JsonSerializer.Serialize(
            new CreateQuizRequest(Guid.NewGuid(), null, 1, QuestionIds: [id]),
            ApiJsonContext.Default.CreateQuizRequest);

        json.ShouldContain($"\"questionIds\":[\"{id}\"]");
    }

    [Fact]
    public void QuizTitles_SearchMode_IsResultadosDeBusqueda()
    {
        var summary = new QuizSummaryResponse(Guid.NewGuid(), Guid.NewGuid(), null, null, "Search", At, null, 3, 0, 0);

        QuizTitles.For(summary).ShouldBe("Resultados de búsqueda");
        QuizTitles.SearchMode.ShouldBe("Search");
    }
}
