using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Net;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Services;

using Refit;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A topic of the custom quiz screen, with its selection state.</summary>
public sealed partial class CustomTopicItem(TopicResponse topic) : ObservableObject
{
    public TopicResponse Topic { get; } = topic;

    public Guid Id => Topic.Id;

    public string Title => Topic.Title;

    public int QuestionCount => Topic.QuestionCount;

    public string QuestionCountText => Topic.QuestionCount switch
    {
        0 => "Sin preguntas todavía",
        1 => "1 pregunta",
        var count => string.Create(CultureInfo.InvariantCulture, $"{count} preguntas"),
    };

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>The topics of one section (block). <see cref="IsAllSelected"/> marks or unmarks all of them.</summary>
public sealed class CustomTopicGroup : ObservableCollection<CustomTopicItem>
{
    private bool _updating;

    public CustomTopicGroup(string name, IEnumerable<CustomTopicItem> topics)
    {
        Name = name;
        foreach (var topic in topics)
        {
            Add(topic);
            topic.PropertyChanged += OnTopicChanged;
        }
    }

    public string Name { get; }

    /// <summary>Raised when the selection of a topic changes.</summary>
    public event EventHandler? SelectionChanged;

    public bool IsAllSelected
    {
        get => Count > 0 && this.All(t => t.IsSelected);
        set
        {
            _updating = true;
            try
            {
                foreach (var topic in this)
                {
                    topic.IsSelected = value;
                }
            }
            finally
            {
                _updating = false;
            }

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsAllSelected)));
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnTopicChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_updating || e.PropertyName != nameof(CustomTopicItem.IsSelected))
        {
            return;
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsAllSelected)));
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>An option of the filter picker.</summary>
public sealed partial class CustomFilterOption(CustomQuizFilterChoice choice, string label) : ObservableObject
{
    public CustomQuizFilterChoice Choice { get; } = choice;

    public string Label { get; } = label;

    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;
}

/// <summary>A saved configuration as a list row. TalkBack reads <see cref="AccessibleText"/> as one unit.</summary>
public sealed class SavedSetupItem(SavedQuizSetup setup, string filterLabel)
{
    public SavedQuizSetup Setup { get; } = setup;

    public string Name => Setup.Name;

    public string Detail => SavedQuizSetupTexts.Detail(Setup, filterLabel);

    public string AccessibleText => $"{Name}. {Detail}";

    public string MoreOptionsDescription => SavedQuizSetupTexts.MoreOptionsOf(Name);
}

/// <summary>Configuration of a custom quiz: topics (alone or by section), filter and number of questions.</summary>
public sealed partial class CustomQuizViewModel : OfflineAwareViewModel, IQueryReceiver
{
    public const string NeedsConnectionHint = "Pendientes de repaso y Marcadas necesitan conexión.";

    private const string MissingExamMessage = "No se ha podido abrir la oposición. Vuelve atrás e inténtalo de nuevo.";

    private const string ExamGoneMessage = "Esta oposición ya no está disponible. Elige otra en Ajustes o en la lista de oposiciones.";

    private readonly IOpoStudyApi _api;

    private readonly INavigationService _navigation;

    private readonly ISelectedExamStore _selectedExams;

    private readonly IOfflineContentStore _offlineContent;

    private readonly IOfflineQuizService _offlineQuizzes;

    private readonly ISavedQuizSetupStore _savedSetups;

    private readonly IDialogService _dialogs;

    private readonly ILogger<CustomQuizViewModel> _logger;

    private Guid _examId;

    public CustomQuizViewModel(
        IOpoStudyApi api,
        INavigationService navigation,
        ISelectedExamStore selectedExams,
        IOfflineContentStore offlineContent,
        IOfflineQuizService offlineQuizzes,
        ISavedQuizSetupStore savedSetups,
        IDialogService dialogs,
        OfflineState offlineState,
        IScreenReaderAnnouncer announcer,
        ILogger<CustomQuizViewModel> logger)
        : base(offlineState, announcer)
    {
        _api = api;
        _navigation = navigation;
        _selectedExams = selectedExams;
        _offlineContent = offlineContent;
        _offlineQuizzes = offlineQuizzes;
        _savedSetups = savedSetups;
        _dialogs = dialogs;
        _logger = logger;

        Filters =
        [
            new(CustomQuizFilterChoice.All, "Todas"),
            new(CustomQuizFilterChoice.Unseen, "Solo no vistas"),
            new(CustomQuizFilterChoice.Mistakes, "Solo falladas"),
            new(CustomQuizFilterChoice.DueReview, "Pendientes de repaso"),
            new(CustomQuizFilterChoice.Bookmarked, "Marcadas"),
        ];
        foreach (var option in Filters)
        {
            option.PropertyChanged += OnFilterOptionChanged;
        }

        Filters[0].IsChecked = true;
    }

    public IReadOnlyList<int> QuestionCountOptions { get; } = [10, 20, 30, 50];

    public IReadOnlyList<CustomFilterOption> Filters { get; }

    public ObservableCollection<CustomTopicGroup> Groups { get; } = [];

    /// <summary>The saved configurations of the exam, most recently used first.</summary>
    public ObservableCollection<SavedSetupItem> SavedSetups { get; } = [];

    public bool HasSavedSetups => SavedSetups.Count > 0;

    [ObservableProperty]
    public partial string ExamName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int SelectedQuestionCount { get; set; } = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowAvailableQuestions))]
    public partial CustomQuizFilterChoice SelectedFilter { get; set; } = CustomQuizFilterChoice.All;

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    /// <summary>Topics chosen.</summary>
    public int SelectedTopicCount => Groups.Sum(g => g.Count(t => t.IsSelected));

    public int TotalTopicCount => Groups.Sum(g => g.Count);

    public string SelectedTopicsText => SelectedTopicCount == 1
        ? "1 tema elegido"
        : string.Create(CultureInfo.InvariantCulture, $"{SelectedTopicCount} temas elegidos");

    /// <summary>Sum of the questions of the chosen topics (only meaningful with the "all" filter).</summary>
    public int AvailableQuestionCount => Groups.Sum(g => g.Where(t => t.IsSelected).Sum(t => t.QuestionCount));

    public string AvailableQuestionsText => AvailableQuestionCount == 1
        ? "1 pregunta disponible"
        : string.Create(CultureInfo.InvariantCulture, $"{AvailableQuestionCount} preguntas disponibles");

    public bool ShowAvailableQuestions => SelectedFilter == CustomQuizFilterChoice.All;

    public bool ServerFiltersDisabled => OfflineState.IsOffline;

    public string FilterHint => ServerFiltersDisabled ? NeedsConnectionHint : string.Empty;

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } id)
        {
            _examId = id;
        }

        if (query.TryGetValue(QueryKeys.ExamName, out var name) && name is string examName)
        {
            ExamName = examName;
        }
    }

    public override async Task OnAppearingAsync()
    {
        ListenToOfflineState();
        if (Groups.Count == 0 && RefreshCommand.CanExecute(null))
        {
            await RefreshCommand.ExecuteAsync(null);
        }
    }

    protected override void RaiseOfflineChanged()
    {
        base.RaiseOfflineChanged();
        UpdateFilterAvailability();
        OnPropertyChanged(nameof(ServerFiltersDisabled));
        OnPropertyChanged(nameof(FilterHint));
    }

    protected override void OnBusyChanged()
    {
        RefreshCommand.NotifyCanExecuteChanged();
        StartCommand.NotifyCanExecuteChanged();
        SaveSetupCommand.NotifyCanExecuteChanged();
        LaunchSetupCommand.NotifyCanExecuteChanged();
        ShowSetupOptionsCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectAll() => SetAll(true);

    [RelayCommand]
    private void SelectNone() => SetAll(false);

    [RelayCommand]
    private void SelectFilter(CustomQuizFilterChoice choice)
    {
        var option = Filters.First(f => f.Choice == choice);
        if (option.IsEnabled)
        {
            SelectedFilter = choice;
        }
    }

    partial void OnSelectedFilterChanged(CustomQuizFilterChoice value)
    {
        foreach (var option in Filters)
        {
            option.IsChecked = option.Choice == value;
        }
    }

    private void OnFilterOptionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CustomFilterOption.IsChecked) && sender is CustomFilterOption { IsChecked: true } option)
        {
            SelectedFilter = option.Choice;
        }
    }

    /// <summary>Due reviews and bookmarks are built by the server, so they are disabled without connection.</summary>
    private void UpdateFilterAvailability()
    {
        var offline = OfflineState.IsOffline;
        foreach (var option in Filters)
        {
            option.IsEnabled = !(offline && option.Choice is CustomQuizFilterChoice.DueReview or CustomQuizFilterChoice.Bookmarked);
        }

        if (!Filters.First(f => f.Choice == SelectedFilter).IsEnabled)
        {
            SelectedFilter = CustomQuizFilterChoice.All;
        }
    }

    private void SetAll(bool selected)
    {
        foreach (var group in Groups)
        {
            group.IsAllSelected = selected;
        }
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(SelectedTopicCount));
        OnPropertyChanged(nameof(SelectedTopicsText));
        OnPropertyChanged(nameof(AvailableQuestionCount));
        OnPropertyChanged(nameof(AvailableQuestionsText));
        StartCommand.NotifyCanExecuteChanged();
        SaveSetupCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        if (_examId == Guid.Empty)
        {
            ErrorMessage = MissingExamMessage;
            return;
        }

        IsBusy = true;
        var online = false;
        try
        {
            var topics = await _api.GetTopicsAsync(_examId, cancellationToken);
            OfflineState.ReportSuccess();
            ShowTopics(topics);
            online = true;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            _selectedExams.Clear();
            ErrorMessage = ExamGoneMessage;
        }
        catch (Exception ex) when (ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            OfflineState.ReportConnectivityFailure();
            await ShowCachedTopicsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }

        await LoadSavedSetupsAsync(cancellationToken);

        // After IsBusy, so the screen is usable while the copy downloads.
        if (online)
        {
            await SaveAnsweredCopyAsync(cancellationToken);
        }
    }

    /// <summary>Keeps the answered questions for offline use. A failure is only logged.</summary>
    private async Task SaveAnsweredCopyAsync(CancellationToken cancellationToken)
    {
        try
        {
            var answered = await _api.GetAnsweredQuestionsAsync(_examId, cancellationToken);
            await _offlineQuizzes.SaveAnsweredAsync(_examId, answered, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogAnsweredCopyFailed(ex, ex.GetType().FullName);
        }
    }

    private async Task ShowCachedTopicsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<TopicResponse>? topics = null;
        try
        {
            var offline = await _offlineContent.GetAsync(_examId, cancellationToken);
            topics = offline?.Topics.Select(t => new TopicResponse(t.Id, t.Number, t.Title, t.Section, t.Questions.Count)).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogLoadFailed(ex, ex.GetType().FullName);
        }

        if (topics is null)
        {
            ErrorMessage = OfflineQuizException.NoContentDownloaded;
            return;
        }

        ShowTopics(topics);
    }

    /// <summary>Groups the topics by section, by number; topics without a section go last.</summary>
    private void ShowTopics(IReadOnlyList<TopicResponse> topics)
    {
        foreach (var group in Groups)
        {
            group.SelectionChanged -= OnSelectionChanged;
        }

        Groups.Clear();
        var withSection = topics
            .Where(t => !string.IsNullOrWhiteSpace(t.Section))
            .OrderBy(t => t.Number)
            .GroupBy(t => t.Section!)
            .OrderBy(g => g.Min(t => t.Number));
        foreach (var section in withSection)
        {
            Groups.Add(new CustomTopicGroup(section.Key, section.Select(t => new CustomTopicItem(t))));
        }

        var others = topics.Where(t => string.IsNullOrWhiteSpace(t.Section)).OrderBy(t => t.Number).ToList();
        if (others.Count > 0)
        {
            Groups.Add(new CustomTopicGroup("Otros temas", others.Select(t => new CustomTopicItem(t))));
        }

        foreach (var group in Groups)
        {
            group.SelectionChanged += OnSelectionChanged;
        }

        IsEmpty = Groups.Count == 0;
        OnSelectionChanged(this, EventArgs.Empty);
        OnPropertyChanged(nameof(TotalTopicCount));
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync(CancellationToken cancellationToken) => await StartCoreAsync(cancellationToken);

    /// <summary>Creates the quiz with the current form. <c>true</c> when the quiz was created and opened.</summary>
    private async Task<bool> StartCoreAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;
        var filter = SelectedFilter;
        var topicIds = SelectedTopicCount == TotalTopicCount
            ? null
            : (IReadOnlyList<Guid>)[.. Groups.SelectMany(g => g).Where(t => t.IsSelected).Select(t => t.Id)];
        try
        {
            if (OfflineState.IsOffline && !NeedsServer(filter))
            {
                return await StartOfflineAsync(topicIds, filter, cancellationToken);
            }

            var request = new CreateQuizRequest(
                _examId,
                null,
                SelectedQuestionCount,
                MistakesOnly: filter == CustomQuizFilterChoice.Mistakes,
                DueOnly: filter == CustomQuizFilterChoice.DueReview,
                BookmarkedOnly: filter == CustomQuizFilterChoice.Bookmarked,
                TopicIds: topicIds,
                UnseenOnly: filter == CustomQuizFilterChoice.Unseen);
            var quiz = await _api.CreateQuizAsync(request, cancellationToken);
            OfflineState.ReportSuccess();
            await OpenQuizAsync(quiz.Id);
            return true;
        }
        catch (Exception ex) when (!NeedsServer(filter) && ConnectivityErrors.IsConnectivityError(ex, cancellationToken))
        {
            LogCreateFailed(ex, ex.GetType().FullName);
            OfflineState.ReportConnectivityFailure();
            return await StartOfflineAsync(topicIds, filter, cancellationToken);
        }
        catch (Exception ex)
        {
            LogCreateFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanStart() => IsNotBusy && SelectedTopicCount > 0;

    private static bool NeedsServer(CustomQuizFilterChoice filter) =>
        filter is CustomQuizFilterChoice.DueReview or CustomQuizFilterChoice.Bookmarked;

    private async Task<bool> StartOfflineAsync(IReadOnlyList<Guid>? topicIds, CustomQuizFilterChoice filter, CancellationToken cancellationToken)
    {
        try
        {
            var offlineFilter = filter switch
            {
                CustomQuizFilterChoice.Unseen => CustomQuizFilter.Unseen,
                CustomQuizFilterChoice.Mistakes => CustomQuizFilter.Mistakes,
                _ => CustomQuizFilter.All,
            };
            var quiz = await _offlineQuizzes.CreateCustomAsync(_examId, topicIds, SelectedQuestionCount, offlineFilter, cancellationToken);
            await OpenQuizAsync(quiz.Id);
            return true;
        }
        catch (OfflineQuizException ex)
        {
            ErrorMessage = ex.Message;
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCreateFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            return false;
        }
    }

    private async Task LoadSavedSetupsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<SavedQuizSetup> setups;
        try
        {
            setups = await _savedSetups.ListAsync(_examId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSavedSetupsFailed(ex, ex.GetType().FullName);
            return;
        }

        SavedSetups.Clear();
        foreach (var setup in setups)
        {
            SavedSetups.Add(new SavedSetupItem(setup, FilterLabel(setup.Filter)));
        }

        OnPropertyChanged(nameof(HasSavedSetups));
    }

    private string FilterLabel(CustomQuizFilterChoice filter) => Filters.First(f => f.Choice == filter).Label;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task SaveSetupAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        var name = await _dialogs.PromptAsync(
            SavedQuizSetupTexts.SaveTitle,
            SavedQuizSetupTexts.SaveMessage,
            SavedQuizSetupTexts.Save,
            SavedQuizSetupTexts.Cancel,
            SavedQuizSetupTexts.NamePlaceholder,
            SavedQuizSetupException.MaxNameLength);
        if (name is null)
        {
            return;
        }

        var topicIds = SelectedTopicCount == TotalTopicCount
            ? null
            : (IReadOnlyList<Guid>)[.. Groups.SelectMany(g => g).Where(t => t.IsSelected).Select(t => t.Id)];
        var setup = new SavedQuizSetup(
            Guid.CreateVersion7(),
            _examId,
            name,
            topicIds,
            SelectedFilter,
            SelectedQuestionCount,
            DateTimeOffset.UtcNow,
            null);
        try
        {
            await _savedSetups.AddAsync(setup, cancellationToken);
        }
        catch (SavedQuizSetupException ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        await LoadSavedSetupsAsync(cancellationToken);
        Announce(SavedQuizSetupTexts.Saved);
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task LaunchSetupAsync(SavedSetupItem? item, CancellationToken cancellationToken)
    {
        if (item is null)
        {
            return;
        }

        ErrorMessage = null;
        var setup = item.Setup;
        if (OfflineState.IsOffline && NeedsServer(setup.Filter))
        {
            ErrorMessage = NeedsConnectionHint;
            return;
        }

        var known = Groups.SelectMany(g => g).ToList();
        var chosen = setup.TopicIds is null
            ? known
            : known.Where(t => setup.TopicIds.Contains(t.Id)).ToList();
        if (chosen.Count == 0)
        {
            ErrorMessage = SavedQuizSetupTexts.TopicsGone;
            return;
        }

        foreach (var topic in known)
        {
            topic.IsSelected = chosen.Contains(topic);
        }

        SelectedFilter = setup.Filter;
        SelectedQuestionCount = setup.QuestionCount;
        if (await StartCoreAsync(cancellationToken))
        {
            await MarkUsedAsync(setup.Id, cancellationToken);
        }
    }

    private async Task MarkUsedAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _savedSetups.MarkUsedAsync(id, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSavedSetupsFailed(ex, ex.GetType().FullName);
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task ShowSetupOptionsAsync(SavedSetupItem? item, CancellationToken cancellationToken)
    {
        if (item is null)
        {
            return;
        }

        ErrorMessage = null;
        var choice = await _dialogs.ChooseAsync(
            item.Name,
            SavedQuizSetupTexts.Cancel,
            [SavedQuizSetupTexts.Rename, SavedQuizSetupTexts.Delete]);
        try
        {
            if (choice == SavedQuizSetupTexts.Rename)
            {
                // The dialog has no initial value, so the current name goes as the placeholder.
                var name = await _dialogs.PromptAsync(
                    SavedQuizSetupTexts.RenameTitle,
                    SavedQuizSetupTexts.RenameMessage,
                    SavedQuizSetupTexts.Save,
                    SavedQuizSetupTexts.Cancel,
                    item.Name,
                    SavedQuizSetupException.MaxNameLength);
                if (name is null)
                {
                    return;
                }

                await _savedSetups.RenameAsync(item.Setup.Id, name, cancellationToken);
            }
            else if (choice == SavedQuizSetupTexts.Delete)
            {
                var confirmed = await _dialogs.ConfirmAsync(
                    SavedQuizSetupTexts.DeleteTitle,
                    SavedQuizSetupTexts.DeleteMessage(item.Name),
                    SavedQuizSetupTexts.Delete,
                    SavedQuizSetupTexts.Cancel);
                if (!confirmed)
                {
                    return;
                }

                await _savedSetups.DeleteAsync(item.Setup.Id, cancellationToken);
            }
            else
            {
                return;
            }
        }
        catch (SavedQuizSetupException ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        await LoadSavedSetupsAsync(cancellationToken);
    }

    private Task OpenQuizAsync(Guid quizId) =>
        _navigation.GoToAsync(
            Routes.Quiz,
            new Dictionary<string, object> { [QueryKeys.QuizId] = quizId, [QueryKeys.QuizTitle] = QuizTitles.Custom });

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not use the saved quiz setups ({ExceptionType})")]
    private partial void LogSavedSetupsFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the topics ({ExceptionType})")]
    private partial void LogLoadFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save the answered questions copy ({ExceptionType})")]
    private partial void LogAnsweredCopyFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the custom quiz ({ExceptionType})")]
    private partial void LogCreateFailed(Exception exception, string? exceptionType);
}