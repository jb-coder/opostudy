using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class TopicsNotesViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IQuestionNoteStore _notes = Substitute.For<IQuestionNoteStore>();
    private readonly Guid _examId = Guid.NewGuid();

    private TopicsViewModel CreateSut()
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).Returns([new TopicResponse(Guid.NewGuid(), 1, "Tema 1. A", null, 10)]);
        _api.GetMistakesAsync(_examId, Arg.Any<CancellationToken>()).Returns(new MistakeSummaryResponse(0, []));
        var sut = new TopicsViewModel(
            _api,
            _navigation,
            Substitute.For<ISelectedExamStore>(),
            _offline.Content,
            _offline.Quizzes,
            _offline.State,
            Substitute.For<IScreenReaderAnnouncer>(),
            _notes,
            NullLogger<TopicsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    [Theory]
    [InlineData(0, "Ninguna todavía")]
    [InlineData(1, "1 nota")]
    [InlineData(3, "3 notas")]
    public async Task OnAppearingAsync_ShowsTheNumberOfNotesOfTheExam(int count, string expected)
    {
        _notes.CountAsync(_examId, Arg.Any<CancellationToken>()).Returns(count);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.NotesText.ShouldBe(expected);
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_StillShowsTheNumberOfNotes()
    {
        _offline.Network.HasInternet.Returns(false);
        _notes.CountAsync(_examId, Arg.Any<CancellationToken>()).Returns(2);
        var sut = CreateSut();
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("no route"));

        await sut.OnAppearingAsync();

        sut.NotesText.ShouldBe("2 notas");
    }

    [Fact]
    public async Task OnAppearingAsync_CountFails_KeepsTheDefaultText()
    {
        _notes.CountAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.NotesText.ShouldBe("Ninguna todavía");
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenNotesCommand_OpensTheListOfTheExam()
    {
        var sut = CreateSut();

        await sut.OpenNotesCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.QuestionNotes,
            Arg.Is<IReadOnlyDictionary<string, object>>(p => (Guid)p[QueryKeys.ExamId] == _examId && (string)p[QueryKeys.ExamName] == "Programador C1"));
    }
}
