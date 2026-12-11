using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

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
    private readonly ISavedQuizSetupStore _setups = Substitute.For<ISavedQuizSetupStore>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 5, 9, 30, 0, TimeSpan.Zero));
    private readonly Guid _examId = Guid.NewGuid();
    private readonly TopicResponse[] _topics =
    [
        new(Guid.NewGuid(), 1, "Tema 1. A", "Bloque I", 10),
        new(Guid.NewGuid(), 2, "Tema 2. B", "Bloque I", 5),
        new(Guid.NewGuid(), 3, "Tema 3. C", "Bloque II", 7),
        new(Guid.NewGuid(), 4, "Tema 4. D", null, 2),
    ];

    public CustomQuizViewModelTests() =>
        _setups.ListAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<SavedQuizSetup>());

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CustomQuizViewModel CreateSut()
    {
        var sut = new CustomQuizViewModel(
            _api,
            _navigation,
            Substitute.For<ISelectedExamStore>(),
            _offline.Content,
            _offline.Quizzes,
            _setups,
            _dialogs,
            _offline.State,
            Substitute.For<IScreenReaderAnnouncer>(),
            _time,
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

    private SavedQuizSetup SavedSetup(string name, IReadOnlyList<Guid>? topicIds, CustomQuizFilterChoice filter = CustomQuizFilterChoice.Unseen, int count = 20) =>
        new(Guid.NewGuid(), _examId, name, topicIds, filter, count, DateTimeOffset.UtcNow, null);

    private async Task<CustomQuizViewModel> LoadedWithSetupsAsync(params SavedQuizSetup[] setups)
    {
        _setups.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns(setups);
        return await LoadedAsync();
    }

    [Fact]
    public async Task OnAppearingAsync_WithSavedSetups_ShowsThemWithDetail()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Mi test", [_topics[0].Id, _topics[1].Id]), SavedSetup("Todo", null, CustomQuizFilterChoice.All, 10));

        sut.HasSavedSetups.ShouldBeTrue();
        sut.SavedSetups[0].Detail.ShouldBe("2 temas · Solo no vistas · 20 preguntas");
        sut.SavedSetups[0].MoreOptionsDescription.ShouldBe("Más opciones de Mi test");
        sut.SavedSetups[1].Detail.ShouldBe("Toda la oposición · Todas · 10 preguntas");
    }

    [Fact]
    public async Task OnAppearingAsync_WithoutSavedSetups_HidesTheSection()
    {
        var sut = await LoadedWithSetupsAsync();

        sut.HasSavedSetups.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_LoadsSavedSetupsFromTheStore()
    {
        GivenApiDown();
        _setups.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns([SavedSetup("Local", null)]);
        var sut = CreateSut();

        await sut.OnAppearingAsync();

        sut.SavedSetups.Select(s => s.Name).ShouldBe(["Local"]);
    }

    [Fact]
    public async Task SaveSetupCommand_WithEveryTopicChosen_SavesNullTopicIds()
    {
        var sut = await LoadedAsync();
        sut.SelectAllCommand.Execute(null);
        sut.SelectFilterCommand.Execute(CustomQuizFilterChoice.Mistakes);
        sut.SelectedQuestionCount = 30;
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), 40).Returns("Todo fallado");

        await sut.SaveSetupCommand.ExecuteAsync(null);

        await _setups.Received(1).AddAsync(
            Arg.Is<SavedQuizSetup>(s => s.Name == "Todo fallado" && s.TopicIds == null && s.ExamId == _examId
                && s.Filter == CustomQuizFilterChoice.Mistakes && s.QuestionCount == 30
                && s.CreatedAt == _time.GetUtcNow()),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaveSetupCommand_WithSomeTopics_SavesTheirIds()
    {
        var sut = await LoadedAsync();
        Item(sut, 3).IsSelected = true;
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), 40).Returns("Solo el 3");

        await sut.SaveSetupCommand.ExecuteAsync(null);

        await _setups.Received(1).AddAsync(
            Arg.Is<SavedQuizSetup>(s => s.TopicIds != null && s.TopicIds.Count == 1 && s.TopicIds[0] == _topics[2].Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaveSetupCommand_PromptCancelled_DoesNothing()
    {
        var sut = await LoadedAsync();
        Item(sut, 1).IsSelected = true;
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<string?>()).Returns((string?)null);

        await sut.SaveSetupCommand.ExecuteAsync(null);

        await _setups.DidNotReceive().AddAsync(Arg.Any<SavedQuizSetup>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaveSetupCommand_RuleBroken_ShowsTheMessage()
    {
        var sut = await LoadedAsync();
        Item(sut, 1).IsSelected = true;
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<string?>()).Returns("Repetida");
        _setups.AddAsync(Arg.Any<SavedQuizSetup>(), Arg.Any<CancellationToken>()).ThrowsAsync(new SavedQuizSetupException(SavedQuizSetupException.DuplicateName));

        await sut.SaveSetupCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(SavedQuizSetupException.DuplicateName);
    }

    [Fact]
    public async Task SaveSetupCommand_WithNoTopicsChosen_CannotExecute()
    {
        var sut = await LoadedAsync();

        sut.SaveSetupCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task LaunchSetupCommand_Online_AppliesTheSetupCreatesTheQuizAndMarksItUsed()
    {
        var setup = SavedSetup("Mi test", [_topics[0].Id, _topics[2].Id], CustomQuizFilterChoice.Unseen, 30);
        var sut = await LoadedWithSetupsAsync(setup);
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.SelectedFilter.ShouldBe(CustomQuizFilterChoice.Unseen);
        sut.SelectedQuestionCount.ShouldBe(30);
        Item(sut, 1).IsSelected.ShouldBeTrue();
        Item(sut, 2).IsSelected.ShouldBeFalse();
        Item(sut, 3).IsSelected.ShouldBeTrue();
        await _api.Received(1).CreateQuizAsync(
            Arg.Is<CreateQuizRequest>(r => r.UnseenOnly && r.QuestionCount == 30 && r.TopicIds != null
                && r.TopicIds.Count == 2 && r.TopicIds.Contains(_topics[0].Id) && r.TopicIds.Contains(_topics[2].Id)),
            Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Quiz, Arg.Any<IReadOnlyDictionary<string, object>?>());
        await _setups.Received(1).MarkUsedAsync(setup.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_NullTopicIds_SelectsEveryTopic()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Todo", null, CustomQuizFilterChoice.All, 10));
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.SelectedTopicCount.ShouldBe(4);
        await _api.Received(1).CreateQuizAsync(Arg.Is<CreateQuizRequest>(r => r.TopicIds == null), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_SomeTopicsGone_IgnoresThem()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Mixta", [_topics[1].Id, Guid.NewGuid()]));
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _api.Received(1).CreateQuizAsync(
            Arg.Is<CreateQuizRequest>(r => r.TopicIds != null && r.TopicIds.Count == 1 && r.TopicIds[0] == _topics[1].Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_AllTopicsGone_ShowsErrorAndDoesNotCreateTheQuiz()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Vieja", [Guid.NewGuid()]));

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.ErrorMessage.ShouldBe("Los temas de esta configuración ya no existen.");
        await _api.DidNotReceive().CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>());
        await _setups.DidNotReceive().MarkUsedAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_CreationFails_DoesNotMarkItUsed()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Mi test", null));
        _api.CreateQuizAsync(Arg.Any<CreateQuizRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(await ProblemAsync("quiz.no_unseen_questions", "Sin preguntas."));

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.ErrorMessage.ShouldBe("Sin preguntas.");
        await _setups.DidNotReceive().MarkUsedAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_OfflineWithServerFilter_ShowsTheConnectionHint()
    {
        GivenApiDown();
        _setups.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns([SavedSetup("Marcadas", null, CustomQuizFilterChoice.Bookmarked)]);
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.ErrorMessage.ShouldBe(CustomQuizViewModel.NeedsConnectionHint);
        await _offline.Quizzes.DidNotReceive().CreateCustomAsync(Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Guid>?>(), Arg.Any<int>(), Arg.Any<CustomQuizFilter>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LaunchSetupCommand_Offline_UsesTheOfflineServiceAndMarksItUsed()
    {
        GivenApiDown();
        var setup = SavedSetup("Sin ver", null, CustomQuizFilterChoice.Unseen, 20);
        _setups.ListAsync(_examId, Arg.Any<CancellationToken>()).Returns([setup]);
        _offline.Quizzes.CreateCustomAsync(_examId, Arg.Any<IReadOnlyCollection<Guid>?>(), Arg.Any<int>(), Arg.Any<CustomQuizFilter>(), Arg.Any<CancellationToken>()).Returns(NewQuiz());
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        await sut.LaunchSetupCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _offline.Quizzes.Received(1).CreateCustomAsync(_examId, null, 20, CustomQuizFilter.Unseen, Arg.Any<CancellationToken>());
        await _setups.Received(1).MarkUsedAsync(setup.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowSetupOptionsCommand_Rename_RenamesAndReloads()
    {
        var setup = SavedSetup("Antes", null);
        var sut = await LoadedWithSetupsAsync(setup);
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("Renombrar");
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), "Ej.: Bloque II sin ver", 40, "Antes").Returns("Después");

        await sut.ShowSetupOptionsCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _setups.Received(1).RenameAsync(setup.Id, "Después", Arg.Any<CancellationToken>());
        await _setups.Received(2).ListAsync(_examId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowSetupOptionsCommand_RenameCancelled_DoesNotRename()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Antes", null));
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("Renombrar");
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<string?>()).Returns((string?)null);

        await sut.ShowSetupOptionsCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _setups.DidNotReceive().RenameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowSetupOptionsCommand_RenameBreaksARule_ShowsTheMessage()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Antes", null));
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("Renombrar");
        _dialogs.PromptAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<string?>()).Returns("Repetida");
        _setups.RenameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new SavedQuizSetupException(SavedQuizSetupException.DuplicateName));

        await sut.ShowSetupOptionsCommand.ExecuteAsync(sut.SavedSetups[0]);

        sut.ErrorMessage.ShouldBe(SavedQuizSetupException.DuplicateName);
    }

    [Fact]
    public async Task ShowSetupOptionsCommand_DeleteConfirmed_DeletesAndReloads()
    {
        var setup = SavedSetup("Borrar", null);
        var sut = await LoadedWithSetupsAsync(setup);
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("Borrar");
        _dialogs.ConfirmAsync(Arg.Any<string>(), "¿Borrar «Borrar»?", "Borrar", "Cancelar").Returns(true);

        await sut.ShowSetupOptionsCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _setups.Received(1).DeleteAsync(setup.Id, Arg.Any<CancellationToken>());
        await _setups.Received(2).ListAsync(_examId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShowSetupOptionsCommand_DeleteNotConfirmed_DoesNotDelete()
    {
        var sut = await LoadedWithSetupsAsync(SavedSetup("Se queda", null));
        _dialogs.ChooseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns("Borrar");
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await sut.ShowSetupOptionsCommand.ExecuteAsync(sut.SavedSetups[0]);

        await _setups.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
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