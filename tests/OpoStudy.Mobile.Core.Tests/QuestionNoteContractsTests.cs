using System.Text.Json;

using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class QuestionNoteContractsTests
{
    private static readonly DateTimeOffset At = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SaveQuestionNoteRequest_RoundTripsThroughTheJsonContext()
    {
        var json = JsonSerializer.Serialize(new SaveQuestionNoteRequest("Un truco", At), ApiJsonContext.Default.SaveQuestionNoteRequest);

        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.SaveQuestionNoteRequest)!;

        back.Text.ShouldBe("Un truco");
        back.UpdatedAt.ShouldBe(At);
    }

    [Fact]
    public void SaveQuestionNoteRequest_NullText_SerializesAsNullToDelete()
    {
        var json = JsonSerializer.Serialize(new SaveQuestionNoteRequest(null, At), ApiJsonContext.Default.SaveQuestionNoteRequest);

        json.ShouldContain("\"text\":null");
    }

    [Fact]
    public void QuestionNoteResponse_ListRoundTripsThroughTheJsonContext()
    {
        var note = new QuestionNoteResponse(Guid.NewGuid(), Guid.NewGuid(), null, "Supuesto 1", "¿Qué?", "Mi nota", At);

        var json = JsonSerializer.Serialize<IReadOnlyList<QuestionNoteResponse>>([note], ApiJsonContext.Default.IReadOnlyListQuestionNoteResponse);
        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.IReadOnlyListQuestionNoteResponse)!;

        back.ShouldHaveSingleItem().ShouldBe(note);
    }

    [Fact]
    public void CreateQuizRequest_NotedOnly_IsSerialized()
    {
        var json = JsonSerializer.Serialize(new CreateQuizRequest(Guid.NewGuid(), null, 10, NotedOnly: true), ApiJsonContext.Default.CreateQuizRequest);

        json.ShouldContain("\"notedOnly\":true");
    }

    [Fact]
    public void QuizTitles_NotesMode_IsPreguntasConNota()
    {
        var summary = new QuizSummaryResponse(Guid.NewGuid(), Guid.NewGuid(), null, null, "Notes", At, null, 3, 0, 0);

        QuizTitles.For(summary).ShouldBe("Preguntas con nota");
        QuizTitles.NotesMode.ShouldBe("Notes");
    }

    [Theory]
    [InlineData(0, "Ninguna todavía")]
    [InlineData(1, "1 nota")]
    [InlineData(3, "3 notas")]
    public void CountRowText_FormatsTheRowOfTopics(int count, string expected) =>
        QuestionNoteTexts.CountRowText(count).ShouldBe(expected);

    [Theory]
    [InlineData(0, "0/1000")]
    [InlineData(42, "42/1000")]
    public void Counter_ShowsTheLengthOverTheMaximum(int length, string expected) =>
        QuestionNoteTexts.Counter(length).ShouldBe(expected);

    [Theory]
    [InlineData(1, "1 pregunta")]
    [InlineData(5, "5 preguntas")]
    public void QuestionCount_UsesTheSingularForOne(int count, string expected) =>
        QuestionNoteTexts.QuestionCount(count).ShouldBe(expected);
}
