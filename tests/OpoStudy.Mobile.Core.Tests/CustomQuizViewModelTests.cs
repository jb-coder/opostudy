using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class CustomQuizViewModelTests
{
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly Guid _examId = Guid.NewGuid();
    private readonly TopicResponse[] _topics =
    [
        new(Guid.NewGuid(), 1, "Tema 1. A", "Bloque I", 10),
        new(Guid.NewGuid(), 2, "Tema 2. B", "Bloque I", 5),
        new(Guid.NewGuid(), 3, "Tema 3. C", "Bloque II", 7),
        new(Guid.NewGuid(), 4, "Tema 4. D", null, 2),
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CustomQuizViewModel CreateSut()
    {
        var sut = new CustomQuizViewModel(
            _api,
            _navigation,
            Substitute.For<ISelectedExamStore>(),
            _offline.Content,
            _offline.Quizzes,
            _offline.State,
            Substitute.For<IScreenReaderAnnouncer>(),
            NullLogger<CustomQuizViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = _examId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private async Task<CustomQuizViewModel> LoadedAsync()
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).Returns(_topics);
        _api.GetAnsweredQuestionsAsync(_examId, Arg.Any<CancellationToken>()).Returns(new AnsweredQuestionsResponse([]));
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        return sut;
    }

    private void GivenApiDown()
    {
        _api.GetTopicsAsync(_examId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        _offline.Network.HasInternet.Returns(false);
        _offline.Content.GetAsync(_examId, Arg.Any<CancellationToken>()).Returns(new OfflineContentResponse(
            _examId,
            "v1",
            new ExamResponse(_examId, "c1", "Programador C1", "Diputación", "C1"),
            [.. _topics.Select(t => new OfflineTopicResponse(t.Id, t.Number, t.Title, t.Section, [new OfflineQuestionResponse(Guid.NewGuid(), "S", "E", "A", [], null, null)]))]));
    }

    private static CustomTopicItem Item(CustomQuizViewModel sut, int index) => sut.Groups.SelectMany(g => g).Single(t => t.Topic.Number == index);

    [Fact]
    public async Task OnAppearingAsync_Online_GroupsBySectionAndKeepsTopicsWithoutSectionLast()
    {
        var sut = await LoadedAsync();

        sut.Groups.Select(g => g.Name).ShouldBe(["Bloque I", "Bloque II", "Otros temas"]);
        sut.Groups[0].Count.ShouldBe(2);
        await _offline.Quizzes.Received(1).SaveAnsweredAsync(_examId, Arg.Any<AnsweredQuestionsResponse>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IsAllSelected_Set_SelectsEveryTopicOfTheSection()
    {
        var sut = await LoadedAsync();

        sut.Groups[0].IsAllSelected = true;

        Item(sut, 1).IsSelected.ShouldBeTrue();
        Item(sut, 2).IsSelected.ShouldBeTrue();
        Item(sut, 3).IsSelected.ShouldBeFalse();
        sut.SelectedTopicCount.ShouldBe(2);
        sut.AvailableQuestionCount.ShouldBe(15);
    }

    [Fact]
    public async Task IsSelected_UnselectingOneTopic_UnmarksTheSection()
    {
        var sut = await LoadedAsync();
        sut.Groups[0].IsAllSelected = true;

        Item(sut, 2).IsSelected = false;

        sut.Groups[0].IsAllSelected.ShouldBeFalse();
        sut.SelectedTopicCount.ShouldBe(1);
    }

    [Fact]
    public async Task StartCommand_WithNoTopicsChosen_CannotExecute()
    {
        var sut = await LoadedAsync();

        sut.StartCommand.CanExecute(null).ShouldBeFalse();
        Item(sut, 1).IsSelected = true;
        sut.StartCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task StartCommand_WithEveryTopicChosen_SendsNullTopicIds()
    {
        var sut = await LoadedAsync();
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());
        sut.SelectAllCommand.Execute(null);

        await sut.StartCommand.ExecuteAsync(null);

        await _api.Received(1).CreateQuizAsync(Arg.Is<CreateQuizRequest>(r => r.TopicIds == null && r.ExamId == _examId), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>?>());
    }

    [Fact]
    public async Task StartCommand_WithSomeTopicsAndUnseenFilter_SendsTheirIdsAndTheFilter()
    {
        var sut = await LoadedAsync();
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());
        sut.Groups[0].IsAllSelected = true;
        sut.SelectFilterCommand.Execute(CustomQuizFilterChoice.Unseen);
        sut.SelectedQuestionCount = 30;

        await sut.StartCommand.ExecuteAsync(null);

        await _api.Received(1).CreateQuizAsync(
            Arg.Is<CreateQuizRequest>(r => r.UnseenOnly && !r.MistakesOnly && r.QuestionCount == 30
                && r.TopicIds != null && r.TopicIds.Count == 2 && r.TopicIds.Contains(_topics[0].Id) && r.TopicIds.Contains(_topics[1].Id)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartCommand_ServerRejectsWith422_ShowsTheMessage()
    {
        var sut = await LoadedAsync();
        Item(sut, 1).IsSelected = true;
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(await ProblemAsync("quiz.no_unseen_questions", "Ya has respondido todas las preguntas de los temas elegidos."));

        await sut.StartCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe("Ya has respondido todas las preguntas de los temas elegidos.");
        await _navigation.DidNotReceive().GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>?>());
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_ShowsCachedTopicsAndDisablesServerFilters()
    {
        GivenApiDown();
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.Groups.Sum(g => g.Count).ShouldBe(4);
        sut.Filters.Single(f => f.Choice == CustomQuizFilterChoice.DueReview).IsEnabled.ShouldBeFalse();
        sut.Filters.Single(f => f.Choice == CustomQuizFilterChoice.Bookmarked).IsEnabled.ShouldBeFalse();
        sut.Filters.Single(f => f.Choice == CustomQuizFilterChoice.Unseen).IsEnabled.ShouldBeTrue();
        sut.ServerFiltersDisabled.ShouldBeTrue();
    }

    [Fact]
    public async Task StartCommand_Offline_CreatesTheQuizWithTheOfflineService()
    {
        GivenApiDown();
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        _offline.Quizzes.CreateCustomAsync(_examId, Arg.Any<IReadOnlyCollection<Guid>?>(), Arg.Any<int>(), Arg.Any<CustomQuizFilter>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());
        Item(sut, 3).IsSelected = true;
        sut.SelectFilterCommand.Execute(CustomQuizFilterChoice.Unseen);

        await sut.StartCommand.ExecuteAsync(null);

        await _offline.Quizzes.Received(1).CreateCustomAsync(
            _examId,
            Arg.Is<IReadOnlyCollection<Guid>?>(ids => ids != null && ids.Count == 1 && ids.Contains(_topics[2].Id)),
            10,
            CustomQuizFilter.Unseen,
            Arg.Any<CancellationToken>());
        await _api.DidNotReceive().CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartCommand_OfflineQuizException_ShowsItsMessage()
    {
        GivenApiDown();
        var sut = CreateSut();
        await sut.OnAppearingAsync();
        Item(sut, 1).IsSelected = true;
        _offline.Quizzes.CreateCustomAsync(_examId, Arg.Any<IReadOnlyCollection<Guid>?>(), Arg.Any<int>(), Arg.Any<CustomQuizFilter>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OfflineQuizException(OfflineQuizException.UnseenNeedsConnection));

        await sut.StartCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(OfflineQuizException.UnseenNeedsConnection);
    }

    [Fact]
    public async Task SelectedTopicsText_ReflectsTheSelection()
    {
        var sut = await LoadedAsync();

        sut.SelectedTopicsText.ShouldBe("0 temas elegidos");
        Item(sut, 1).IsSelected = true;
        sut.SelectedTopicsText.ShouldBe("1 tema elegido");
        sut.AvailableQuestionsText.ShouldBe("10 preguntas disponibles");
        sut.SelectNoneCommand.Execute(null);
        sut.SelectedTopicCount.ShouldBe(0);
    }

    private static QuizResponse NewQuiz() => new(Guid.NewGuid(), Guid.NewGuid(), null, "Custom", DateTimeOffset.UtcNow, null, 0, 0, []);

    private static async Task<ApiException> ProblemAsync(string code, string title)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/v1/quizzes");
        var response = new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent($$"""{"title":"{{title}}","status":422,"code":"{{code}}"}""", System.Text.Encoding.UTF8, "application/problem+json"),
        };
        return await ApiException.Create(request, HttpMethod.Post, response, new RefitSettings());
    }
}
