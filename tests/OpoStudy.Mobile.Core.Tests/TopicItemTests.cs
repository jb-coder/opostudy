using OpoStudy.Contracts.Exams;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class TopicItemTests
{
    [Fact]
    public void DetailText_WithSection_JoinsSectionAndCount()
    {
        var sut = new TopicItem(new TopicResponse(Guid.NewGuid(), 1, "Tema 1. Título", "Bloque I", 10));

        sut.DetailText.ShouldBe("Bloque I · 10 preguntas");
    }

    [Fact]
    public void DetailText_WithoutSection_IsOnlyTheCount()
    {
        var sut = new TopicItem(new TopicResponse(Guid.NewGuid(), 1, "Tema 1. Título", null, 1));

        sut.DetailText.ShouldBe("1 pregunta");
    }

    [Fact]
    public void DetailText_MistakesModeChanges_FollowsTheCount()
    {
        var sut = new TopicItem(new TopicResponse(Guid.NewGuid(), 1, "Tema 1. Título", "Bloque I", 10));
        var raised = new List<string?>();
        sut.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        sut.MistakesMode = true;
        sut.MistakeCount = 3;

        raised.ShouldContain(nameof(TopicItem.DetailText));
        sut.DetailText.ShouldBe("Bloque I · 3 falladas");
    }
}
