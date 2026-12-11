using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.MockExams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;

using Refit;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>An answer option of a mock exam question. The chosen one is marked, but never graded until the exam is submitted.</summary>
public sealed partial class MockExamOptionItem(Guid id, string letter, string text) : ObservableObject
{
    public Guid Id { get; } = id;

    public string Letter { get; } = letter;

    public string Text { get; } = text;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyPropertyChangedFor(nameof(HasStateText))]
    [NotifyPropertyChangedFor(nameof(AccessibilityText))]
    [NotifyPropertyChangedFor(nameof(State))]
    public partial bool IsSelected { get; set; }

    public OptionState State => IsSelected ? OptionState.Selected : OptionState.Neutral;

    public string StateText => IsSelected ? "Seleccionada" : string.Empty;

    public bool HasStateText => IsSelected;

    public string AccessibilityText => IsSelected ? $"Opción {Letter}: {Text}. Seleccionada" : $"Opción {Letter}: {Text}";
}

/// <summary>A question of a mock exam, with the option chosen so far.</summary>
public sealed partial class MockExamQuestionItem : ObservableObject
{
    public MockExamQuestionItem(MockExamQuestionResponse question, int number)
        : this(NotNull(question).QuestionId, number, question.Statement, question.Options)
    {
    }

    /// <summary>A question of an official exam: it keeps the original number, may be a reserve and may belong to a case.</summary>
    /// <param name="question">The question as the API sent it.</param>
    /// <param name="partTitle">The title of its part when it is the first question of that part, so the screen shows it when the part changes.</param>
    /// <param name="caseBlock">The shared text of its case, if it has one.</param>
    public MockExamQuestionItem(OfficialExamQuestionResponse question, string? partTitle, ExamCaseBlock? caseBlock)
        : this(NotNull(question).QuestionId, question.Number, question.Statement, question.Options)
    {
        IsOfficial = true;
        IsReserve = question.IsReserve;
        PartNumber = question.Part;
        PartTitle = partTitle;
        Case = caseBlock;
    }

    private static T NotNull<T>(T? value)
        where T : class => value ?? throw new ArgumentNullException(nameof(value));

    private MockExamQuestionItem(Guid id, int number, string statement, IReadOnlyList<QuizOptionResponse> options)
    {
        Id = id;
        Number = number;
        Statement = statement;
        Options = [.. options.OrderBy(o => o.Order).Select((o, i) => new MockExamOptionItem(o.Id, ((char)('A' + i)).ToString(), o.Text))];
    }

    public bool IsOfficial { get; }

    public bool IsReserve { get; }

    public int PartNumber { get; }

    /// <summary>Set only on the first question of each part: the title of the part that begins.</summary>
    public string? PartTitle { get; }

    public bool HasPartTitle => !string.IsNullOrEmpty(PartTitle);

    public ExamCaseBlock? Case { get; }

    public bool HasCase => Case is not null;

    /// <summary>"Pregunta 84 · Reserva": the number of the original exam. Empty in a mock exam.</summary>
    public string Header => IsOfficial ? OfficialExamTexts.QuestionHeader(Number, IsReserve) : string.Empty;

    public bool HasHeader => IsOfficial;

    /// <summary>What the screen reader says for the header: the reserve is a word, not a dot.</summary>
    public string HeaderDescription => IsOfficial ? OfficialExamTexts.QuestionAccessibility(Number, IsReserve) : string.Empty;

    public Guid Id { get; }

    public int Number { get; }

    public string Statement { get; }

    public IReadOnlyList<MockExamOptionItem> Options { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnswered))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(IndexLabel))]
    [NotifyPropertyChangedFor(nameof(IndexDescription))]
    public partial Guid? SelectedOptionId { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IndexDescription))]
    public partial bool IsCurrent { get; set; }

    /// <summary>Optional confidence (<see cref="ConfidenceChoice"/>); it can be marked before or after choosing an option.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(IndexLabel))]
    [NotifyPropertyChangedFor(nameof(IndexDescription))]
    public partial string? Confidence { get; set; }

    /// <summary>Time spent on the question, adding up every visit while the screen was on and the question was the current one.</summary>
    public TimeSpan TimeSpent { get; set; }

    public bool IsAnswered => SelectedOptionId is not null;

    public string StatusText => !IsAnswered ? "en blanco" : Confidence == ConfidenceChoice.Unsure ? "dudosa" : "respondida";

    [RelayCommand]
    private void ToggleConfidence(string? choice) => Confidence = ConfidenceChoice.Toggle(Confidence, choice);

    public string NumberText => Number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Visible text of the index tile: the number, with a "?" when answered as unsure (a mark that does not depend on color). The reader hears the state in <see cref="IndexDescription"/>.</summary>
    public string IndexLabel => IsAnswered && Confidence == ConfidenceChoice.Unsure ? NumberText + "?" : NumberText;

    /// <summary>What the screen reader says for the index button: the state is text, not only a color.</summary>
    public string IndexDescription => IsOfficial
        ? OfficialExamTexts.IndexQuestionDescription(Number, IsReserve, StatusText, IsCurrent)
        : IsCurrent ? $"Pregunta {Number}, {StatusText}, actual" : $"Pregunta {Number}, {StatusText}";

    public void Select(Guid optionId)
    {
        SelectedOptionId = optionId;
        foreach (var option in Options)
        {
            option.IsSelected = option.Id == optionId;
        }
    }

    public void Clear()
    {
        SelectedOptionId = null;
        Confidence = null;
        foreach (var option in Options)
        {
            option.IsSelected = false;
        }
    }
}

/// <summary>The correction of one question once the mock exam is submitted.</summary>
public sealed record MockExamResultLine(
    int Number,
    string Statement,
    string Outcome,
    string OutcomeText,
    string YourAnswerText,
    string CorrectAnswerText,
    bool ShowDetails,
    string Explanation,
    string ReferenceText,
    bool IsReserve = false,
    string? CaseTitle = null,
    string? OutdatedText = null,
    string? SourceUrl = null,
    string? SourceChangeNotice = null,
    string? TimeText = null)
{
    public bool HasTimeText => !string.IsNullOrEmpty(TimeText);

    public bool HasSourceChangeNotice => !string.IsNullOrEmpty(SourceChangeNotice);

    /// <summary>The source link is offered with the details of a failed question, when it has a valid one.</summary>
    public bool HasSourceUrl => ShowDetails && SourceLinkTexts.TryGetUri(SourceUrl, out _);

    public string SourceLinkText => SourceLinkTexts.Label(SourceUrl);

    public string SourceLinkDescription => SourceLinkTexts.Description(SourceUrl);

    public bool IsCorrect => Outcome == "Correct";

    public bool IsIncorrect => Outcome == "Incorrect";

    public string NumberedStatement => $"{Number}. {Statement}";

    public bool HasOutdatedText => !string.IsNullOrEmpty(OutdatedText);

    /// <summary>"Reserva · Supuesto A": extra context of an official exam question. Empty otherwise.</summary>
    public string MetaText => string.Join(" · ", new[] { IsReserve ? "Reserva" : null, CaseTitle }.Where(t => !string.IsNullOrEmpty(t)));

    public bool HasMetaText => MetaText.Length > 0;

    public string AccessibilityText =>
        $"{(IsReserve ? $"Pregunta {Number}, de reserva" : $"Pregunta {Number}")}: {OutcomeText}. {Statement}{(HasOutdatedText ? $". Aviso: {OutdatedText}" : string.Empty)}{(HasSourceChangeNotice ? $". Aviso: {SourceChangeNotice}" : string.Empty)}{(HasTimeText ? $". {TimeText}" : string.Empty)}";
}

/// <summary>A timed mock exam: answer, change or leave questions blank, and submit once (or when the time is up).</summary>
public sealed partial class MockExamViewModel(
    IOpoStudyApi api,
    INavigationService navigation,
    IDialogService dialogs,
    IScreenReaderAnnouncer announcer,
    IExternalLinkOpener linkOpener,
    TimeProvider timeProvider,
    IAppLifecycle lifecycle,
    ILogger<MockExamViewModel> logger) : ViewModelBase(announcer), IQueryReceiver, IDisposable
{
    private const string MissingExerciseMessage = "No se ha podido abrir el ejercicio. Vuelve atrás e inténtalo de nuevo.";

    private static readonly TimeSpan LowTime = TimeSpan.FromMinutes(5);

    private static readonly int[] AnnouncementMinutes = [10, 5, 1];

    private readonly HashSet<int> _announced = [];

    // Measures the current question only: when the question changes, what it measured is added to the previous one.
    private readonly QuestionStopwatch _stopwatch = new(timeProvider);

    private bool _pageVisible = true;

    private Guid _examId;

    private int _exerciseNumber;

    private decimal? _passScore;

    private Guid _attemptId;

    private Guid _officialExamId;

    private int _durationMinutes;

    private DateTimeOffset _deadline;

    private ITimer? _timer;

    private bool _createStarted;

    private bool _isLeaving;

    private int _expired;

    public ObservableCollection<MockExamQuestionItem> Questions { get; } = [];

    /// <summary>The question index: one group in a mock exam, one per part (with its title) in an official exam.</summary>
    public ObservableCollection<MockExamIndexGroup> IndexGroups { get; } = [];

    /// <summary>The screen shows an official exam (original numbers, parts and cases) instead of a mock exam.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowMockBreakdown))]
    [NotifyPropertyChangedFor(nameof(ShowOfficialResult))]
    [NotifyPropertyChangedFor(nameof(AnotherText))]
    public partial bool IsOfficial { get; set; }

    public bool ShowMockBreakdown => !IsOfficial;

    public bool ShowOfficialResult => IsOfficial;

    public string AnotherText => IsOfficial ? "Volver a los simulacros" : "Hacer otro simulacro";

    [ObservableProperty]
    public partial string Title { get; set; } = MockExamTexts.ScreenTitle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowLoadError))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAnswer))]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAnswer))]
    public partial bool IsSubmitting { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowExam))]
    public partial bool IsFinished { get; set; }

    /// <summary>The creation, question and submission view; the result has its own scroll so it opens at the top.</summary>
    public bool ShowExam => !IsFinished;

    /// <summary>The time is up: the answers are blocked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAnswer))]
    public partial bool IsLocked { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowLoadError))]
    public partial bool LoadFailed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSubmitError))]
    public partial bool SubmitFailed { get; set; }

    public bool CanAnswer => IsRunning && !IsLocked && !IsSubmitting;

    public bool ShowLoadError => LoadFailed && !IsLoading;

    public bool ShowSubmitError => SubmitFailed && IsRunning;

    [ObservableProperty]
    public partial string RemainingText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RemainingDescription { get; set; } = string.Empty;

    /// <summary>Five minutes or less are left. The screen also shows <see cref="MockExamTexts.TimeLow"/>, so it does not rely on color.</summary>
    [ObservableProperty]
    public partial bool IsTimeLow { get; set; }

    public string TimeLowText => IsTimeLow ? MockExamTexts.TimeLow : string.Empty;

    [ObservableProperty]
    public partial MockExamQuestionItem? CurrentQuestion { get; set; }

    [ObservableProperty]
    public partial int CurrentIndex { get; set; }

    [ObservableProperty]
    public partial string PositionText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AnsweredText { get; set; } = string.Empty;

    /// <summary>Answered questions over the total, 0 to 1 (0 when there are no questions).</summary>
    [ObservableProperty]
    public partial double AnsweredProgress { get; set; }

    public bool CanGoPrevious => CurrentIndex > 0;

    public bool CanGoNext => CurrentIndex < Questions.Count - 1;

    // ---- Result ----

    [ObservableProperty]
    public partial string ScoreText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPassed { get; set; }

    [ObservableProperty]
    public partial string PassedText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PassScoreText { get; set; } = string.Empty;

    /// <summary>Why the exam is not passed (a part under its minimum, or the total). Empty when passed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotPassedReason))]
    public partial string NotPassedReason { get; set; } = string.Empty;

    public bool HasNotPassedReason => NotPassedReason.Length > 0;

    public IReadOnlyList<OfficialPartResultLine> PartLines { get; private set; } = [];

    public IReadOnlyList<ExamSourceLink> Sources { get; private set; } = [];

    public bool HasSources => Sources.Count > 0;

    [ObservableProperty]
    public partial string BreakdownText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NetText { get; set; } = string.Empty;

    /// <summary>"Dudosas respondidas: …" line of a mock exam result; empty when no unsure question was answered.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRiskLine))]
    public partial string UnsureText { get; set; } = string.Empty;

    /// <summary>What answering the unsure questions did to the score; empty when there is nothing to say (and in official exams).</summary>
    [ObservableProperty]
    public partial string RiskText { get; set; } = string.Empty;

    public bool HasRiskLine => ShowMockBreakdown && UnsureText.Length > 0;

    /// <summary>"Tu ritmo: …" line of a mock exam result; empty without timed answers (and in official exams).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPaceLine))]
    public partial string PaceText { get; set; } = string.Empty;

    /// <summary>The projection of the whole exam at the user's pace; empty below the minimum of timed answers.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProjectionLine))]
    public partial string ProjectionText { get; set; } = string.Empty;

    /// <summary>"Donde más tardaste: …"; empty without timed answers.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSlowestLine))]
    public partial string SlowestText { get; set; } = string.Empty;

    public bool HasPaceLine => ShowMockBreakdown && PaceText.Length > 0;

    public bool HasProjectionLine => ShowMockBreakdown && ProjectionText.Length > 0;

    public bool HasSlowestLine => ShowMockBreakdown && SlowestText.Length > 0;

    [ObservableProperty]
    public partial string TimeText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLate { get; set; }

    public string LateText => IsLate ? "Entregado fuera de tiempo" : string.Empty;

    [ObservableProperty]
    public partial string XpText { get; set; } = string.Empty;

    public bool HasXpText => XpText.Length > 0;

    [ObservableProperty]
    public partial IReadOnlyList<MockExamResultLine> ResultLines { get; set; } = [];

    public void ApplyQuery(IReadOnlyDictionary<string, object> query)
    {
        if (QueryValues.ReadGuid(query, QueryKeys.ExamId) is { } examId)
        {
            _examId = examId;
        }

        if (QueryValues.ReadGuid(query, QueryKeys.OfficialExamId) is { } officialExamId)
        {
            _officialExamId = officialExamId;
            IsOfficial = true;
        }

        if (query.TryGetValue(QueryKeys.ExerciseNumber, out var number))
        {
            _exerciseNumber = number switch
            {
                int value => value,
                string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => _exerciseNumber,
            };
        }

        if (query.TryGetValue(QueryKeys.PassScore, out var score))
        {
            _passScore = score switch
            {
                decimal value => value,
                double value => (decimal)value,
                string text when decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => _passScore,
            };
        }
    }

    public override async Task OnAppearingAsync()
    {
        lifecycle.Stopped -= OnAppStopped;
        lifecycle.Resumed -= OnAppResumed;
        lifecycle.Stopped += OnAppStopped;
        lifecycle.Resumed += OnAppResumed;
        _pageVisible = true;
        ResumeQuestionTimer();

        if (_createStarted)
        {
            // The page came back (e.g. after a dialog): the timer was stopped when it went away.
            if (IsRunning && !IsLocked && _timer is null)
            {
                StartTimer();
            }

            return;
        }

        _createStarted = true;
        await CreateAsync();
    }

    public override void OnDisappearing()
    {
        lifecycle.Stopped -= OnAppStopped;
        lifecycle.Resumed -= OnAppResumed;
        _pageVisible = false;
        _stopwatch.Pause();
        StopTimer();
        base.OnDisappearing();
    }

    public void Dispose()
    {
        lifecycle.Stopped -= OnAppStopped;
        lifecycle.Resumed -= OnAppResumed;
        StopTimer();
        GC.SuppressFinalize(this);
    }

    private void OnAppStopped(object? sender, EventArgs e) => _stopwatch.Pause();

    private void OnAppResumed(object? sender, EventArgs e) => ResumeQuestionTimer();

    /// <summary>Continues the time of the current question, if the page is on screen and the exam is not over.</summary>
    private void ResumeQuestionTimer()
    {
        if (_pageVisible && !IsFinished && CurrentQuestion is not null)
        {
            _stopwatch.Resume();
        }
    }

    /// <summary>Adds what the stopwatch measured to the current question and stops it.</summary>
    private void CommitQuestionTime()
    {
        if (CurrentQuestion is { } question)
        {
            _stopwatch.Pause();
            question.TimeSpent += _stopwatch.Elapsed;
        }

        _stopwatch.Reset();
    }

    partial void OnIsRunningChanged(bool value) => RefreshCommands();

    partial void OnIsSubmittingChanged(bool value) => RefreshCommands();

    partial void OnIsLockedChanged(bool value) => RefreshCommands();

    partial void OnSubmitFailedChanged(bool value) => RefreshCommands();

    partial void OnCurrentIndexChanged(int value)
    {
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        RefreshCommands();
    }

    partial void OnXpTextChanged(string value) => OnPropertyChanged(nameof(HasXpText));

    partial void OnIsTimeLowChanged(bool value) => OnPropertyChanged(nameof(TimeLowText));

    partial void OnIsLateChanged(bool value) => OnPropertyChanged(nameof(LateText));

    private void RefreshCommands()
    {
        SelectOptionCommand.NotifyCanExecuteChanged();
        ClearAnswerCommand.NotifyCanExecuteChanged();
        SubmitCommand.NotifyCanExecuteChanged();
        RetrySubmitCommand.NotifyCanExecuteChanged();
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    // ---- Creation ----

    private async Task CreateAsync()
    {
        ErrorMessage = null;
        LoadFailed = false;
        if (IsOfficial ? _officialExamId == Guid.Empty : _examId == Guid.Empty || _exerciseNumber < 1)
        {
            ErrorMessage = MissingExerciseMessage;
            LoadFailed = true;
            return;
        }

        IsLoading = true;
        try
        {
            var session = IsOfficial
                ? ToSession(await api.StartOfficialExamAsync(_officialExamId, PageToken))
                : ToSession(await api.CreateMockExamAsync(new CreateMockExamRequest(_examId, _exerciseNumber, _passScore), PageToken));
            Apply(session);
            IsRunning = true;
            StartTimer();
        }
        catch (OperationCanceledException)
        {
            // The user left before the exam was created.
        }
        catch (Exception ex)
        {
            LogCreateFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            LoadFailed = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>What both kinds of exam have in common once created: the screen only knows this.</summary>
    private sealed record ExamSession(
        Guid Id,
        string Title,
        int DurationMinutes,
        IReadOnlyList<MockExamQuestionItem> Questions,
        IReadOnlyList<MockExamIndexGroup> IndexGroups);

    private static ExamSession ToSession(MockExamResponse exam)
    {
        var number = 1;
        var questions = exam.Questions.OrderBy(q => q.Order).Select(q => new MockExamQuestionItem(q, number++)).ToList();
        return new ExamSession(exam.Id, exam.Title, exam.DurationMinutes, questions, [new MockExamIndexGroup(null, questions)]);
    }

    private static ExamSession ToSession(OfficialExamAttemptResponse exam)
    {
        var cases = exam.Cases.ToDictionary(c => c.Code, c => new ExamCaseBlock(c.Title, c.Statement));
        var partTitles = exam.Parts.ToDictionary(p => p.Number, p => p.Title);
        var questions = new List<MockExamQuestionItem>();
        var groups = new List<MockExamIndexGroup>();
        var previousPart = (int?)null;
        foreach (var question in exam.Questions.OrderBy(q => q.Order))
        {
            var partTitle = partTitles.GetValueOrDefault(question.Part) ?? OfficialExamTexts.PartName(question.Part);
            var startsPart = previousPart != question.Part;
            previousPart = question.Part;
            var block = question.CaseCode is { } code ? cases.GetValueOrDefault(code) : null;
            var item = new MockExamQuestionItem(question, startsPart ? partTitle : null, block);
            questions.Add(item);
            if (startsPart)
            {
                groups.Add(new MockExamIndexGroup(partTitle, [item]));
            }
            else
            {
                // Groups are immutable records: replace the last one with the question added.
                var last = groups[^1];
                groups[^1] = last with { Questions = [.. last.Questions, item] };
            }
        }

        return new ExamSession(exam.Id, exam.Title, exam.DurationMinutes, questions, groups);
    }

    private void Apply(ExamSession exam)
    {
        _attemptId = exam.Id;
        _durationMinutes = exam.DurationMinutes;
        Title = exam.Title;

        // The deadline is local: it does not depend on the server clock and keeps running in the background.
        _deadline = timeProvider.GetUtcNow() + TimeSpan.FromMinutes(exam.DurationMinutes);
        RemainingText = MockExamTexts.Clock(TimeSpan.FromMinutes(exam.DurationMinutes));
        RemainingDescription = MockExamTexts.RemainingDescription(TimeSpan.FromMinutes(exam.DurationMinutes));

        Questions.Clear();
        foreach (var question in exam.Questions)
        {
            Questions.Add(question);
        }

        IndexGroups.Clear();
        foreach (var group in exam.IndexGroups)
        {
            IndexGroups.Add(group);
        }

        GoTo(0);
    }

    // ---- Timer ----

    private void StartTimer()
    {
        StopTimer();

        // The timer fires on a thread-pool thread. Ticks are posted back to the context that started it
        // (the UI thread in the app), because they change bound properties, command states and collections.
        // Without a context (unit tests) they run inline.
        var context = SynchronizationContext.Current;
        _timer = timeProvider.CreateTimer(
            _ =>
            {
                if (context is null)
                {
                    Tick();
                }
                else
                {
                    context.Post(_ => Tick(), null);
                }
            },
            null,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1));
    }

    private void StopTimer()
    {
        var timer = _timer;
        _timer = null;
        timer?.Dispose();
    }

    private void Tick()
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        var remaining = _deadline - timeProvider.GetUtcNow();
        if (remaining <= TimeSpan.Zero)
        {
            Expire();
            return;
        }

        RemainingText = MockExamTexts.Clock(remaining);
        RemainingDescription = MockExamTexts.RemainingDescription(remaining);
        IsTimeLow = remaining <= LowTime;
        AnnounceThresholds(remaining);
    }

    /// <summary>Announces 10, 5 and 1 minutes left, once each. If several are crossed at once, only the closest one is said.</summary>
    private void AnnounceThresholds(TimeSpan remaining)
    {
        int? toAnnounce = null;
        foreach (var minutes in AnnouncementMinutes)
        {
            if (remaining <= TimeSpan.FromMinutes(minutes) && minutes < _durationMinutes && _announced.Add(minutes))
            {
                toAnnounce = minutes;
            }
        }

        if (toAnnounce is { } value)
        {
            Announce(MockExamTexts.Announcement(value));
        }
    }

    private void Expire()
    {
        if (Interlocked.Exchange(ref _expired, 1) == 1)
        {
            return;
        }

        StopTimer();
        RemainingText = MockExamTexts.Clock(TimeSpan.Zero);
        RemainingDescription = MockExamTexts.RemainingDescription(TimeSpan.Zero);
        IsTimeLow = true;
        IsLocked = true;
        Announce(IsOfficial ? "Tiempo agotado. Entregando el examen." : MockExamTexts.TimeUp);
        _ = SubmitCoreAsync();
    }

    // ---- Answering ----

    private bool CanSelect(MockExamOptionItem? option) => CanAnswer && option is not null;

    [RelayCommand(CanExecute = nameof(CanSelect))]
    private void SelectOption(MockExamOptionItem option)
    {
        ArgumentNullException.ThrowIfNull(option);

        CurrentQuestion?.Select(option.Id);
        UpdateProgress();
    }

    private bool CanClear() => CanAnswer && CurrentQuestion?.IsAnswered == true;

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void ClearAnswer()
    {
        CurrentQuestion?.Clear();
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        var answered = Questions.Count(q => q.IsAnswered);
        PositionText = IsOfficial
            ? OfficialExamTexts.Position(CurrentIndex + 1, Questions.Count)
            : MockExamTexts.Position(CurrentIndex + 1, Questions.Count);
        AnsweredText = MockExamTexts.Answered(answered, Questions.Count);
        AnsweredProgress = Questions.Count == 0 ? 0 : (double)answered / Questions.Count;
        ClearAnswerCommand.NotifyCanExecuteChanged();
    }

    private void GoTo(int index)
    {
        if (index < 0 || index >= Questions.Count)
        {
            return;
        }

        CommitQuestionTime();
        foreach (var question in Questions)
        {
            question.IsCurrent = false;
        }

        CurrentQuestion = Questions[index];
        CurrentQuestion.IsCurrent = true;
        CurrentQuestion.Case?.MarkShown();
        CurrentIndex = index;
        UpdateProgress();
        ResumeQuestionTimer();
    }

    private bool CanPrevious() => IsRunning && CanGoPrevious;

    [RelayCommand(CanExecute = nameof(CanPrevious))]
    private void Previous() => GoTo(CurrentIndex - 1);

    private bool CanNext() => IsRunning && CanGoNext;

    [RelayCommand(CanExecute = nameof(CanNext))]
    private void Next() => GoTo(CurrentIndex + 1);

    [RelayCommand]
    private void GoToQuestion(MockExamQuestionItem question)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (IsRunning)
        {
            GoTo(Questions.IndexOf(question));
        }
    }

    // ---- Submission ----

    private bool CanSubmit() => IsRunning && !IsSubmitting && !IsLocked;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        var blanks = Questions.Count(q => !q.IsAnswered);
        var confirmed = await dialogs.ConfirmAsync("Entregar", MockExamTexts.SubmitConfirmation(blanks), "Entregar", "Seguir");
        if (confirmed)
        {
            await SubmitCoreAsync();
        }
    }

    private bool CanRetrySubmit() => IsRunning && SubmitFailed && !IsSubmitting;

    [RelayCommand(CanExecute = nameof(CanRetrySubmit))]
    private Task RetrySubmitAsync() => SubmitCoreAsync();

    /// <summary>Sends the answered questions. The answers are kept if it fails, so it can be retried.</summary>
    private async Task SubmitCoreAsync()
    {
        if (IsSubmitting || IsFinished || !IsRunning)
        {
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;
        SubmitFailed = false;
        try
        {
            // The time of the question on screen counts up to the submission; the server applies the cap of 5 minutes.
            CommitQuestionTime();
            var answers = Questions
                .Where(q => q.SelectedOptionId is not null)
                .Select(q => new MockExamAnswer(q.Id, q.SelectedOptionId!.Value, q.Confidence, QuestionStopwatch.ToMilliseconds(q.TimeSpent)))
                .ToList();
            var (result, xpGained) = await SendAsync(new SubmitMockExamRequest(answers));
            ShowResult(result, xpGained);
        }
        catch (Exception ex)
        {
            LogSubmitFailed(ex, ex.GetType().FullName);
            ErrorMessage = ApiErrorMessages.From(ex);
            SubmitFailed = true;

            // The exam goes on: the question on screen keeps counting.
            ResumeQuestionTimer();
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    /// <summary>Sends the answers of the running exam, whichever kind it is, and returns the result in the common shape.</summary>
    private async Task<(ExamResult Result, int? XpGained)> SendAsync(SubmitMockExamRequest request)
    {
        try
        {
            if (IsOfficial)
            {
                var official = await api.SubmitOfficialExamAsync(_attemptId, request, CancellationToken.None);
                return (ToResult(official.Result), official.XpGained);
            }

            var mock = await api.SubmitMockExamAsync(_attemptId, request, CancellationToken.None);
            return (ToResult(mock.Result), mock.XpGained);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            // Already submitted: the previous response was lost. Read the result instead.
            return IsOfficial
                ? (ToResult(await api.GetOfficialExamResultAsync(_attemptId, CancellationToken.None)), null)
                : (ToResult(await api.GetMockExamResultAsync(_attemptId, CancellationToken.None)), null);
        }
    }

    /// <summary>What both kinds of result have in common, with the texts ready to show. Parts and sources are empty in a mock exam.</summary>
    private sealed record ExamResult(
        string Title,
        DateTimeOffset StartedAt,
        DateTimeOffset FinishedAt,
        bool SubmittedLate,
        bool Passed,
        string ScoreText,
        string PassScoreText,
        string NotPassedReason,
        string BreakdownText,
        string NetText,
        string UnsureText,
        string RiskText,
        string PaceText,
        string ProjectionText,
        string SlowestText,
        IReadOnlyList<OfficialPartResultLine> Parts,
        IReadOnlyList<ExamSourceLink> Sources,
        IReadOnlyList<MockExamResultLine> Lines);

    private ExamResult ToResult(MockExamResultResponse result) => new(
        result.Title,
        result.StartedAt,
        result.FinishedAt,
        result.SubmittedLate,
        result.Passed,
        MockExamTexts.ScoreLine(result.Score, result.MaxScore),
        $"Nota para aprobar: {MockExamTexts.Number(result.PassScore)}",
        string.Empty,
        MockExamTexts.Breakdown(result.CorrectCount, result.IncorrectCount, result.BlankCount),
        MockExamTexts.NetCalculation(result.CorrectCount, result.IncorrectCount, result.PenaltyRatio),
        result.RiskEffect is null ? string.Empty : MockExamTexts.UnsureAnswered(result.UnsureCorrectCount, result.UnsureIncorrectCount),
        result.RiskEffect is { } effect ? MockExamTexts.RiskEffect(effect) : string.Empty,
        result.AverageSeconds is { } average
            ? MockExamTexts.PaceLine(average, result.ExamSecondsPerQuestion, result.QuestionCount, _durationMinutes)
            : string.Empty,
        result.AverageSeconds is { } projectedAverage
            ? MockExamTexts.ProjectionLine(projectedAverage, result.TimedAnswerCount, result.QuestionCount, _durationMinutes)
            : string.Empty,
        MockExamTexts.SlowestLine(result.Items.Where(i => i.TimeSpentMs is not null).Select(i => (i.Order + 1, i.TimeSpentMs!.Value))),
        [],
        [],
        [.. result.Items.OrderBy(i => i.Order).Select(ToLine)]);

    private static ExamResult ToResult(OfficialExamResultResponse result)
    {
        var cases = result.Cases.ToDictionary(c => c.Code, c => c.Title);
        return new ExamResult(
            result.Title,
            result.StartedAt,
            result.FinishedAt,
            result.SubmittedLate,
            result.Passed,
            OfficialExamTexts.ScoreLine(result.Score, result.MaxScore),
            OfficialExamTexts.PassRequirement(result.PassScore, result.Parts.Any(p => p.PassScore is not null)),
            OfficialExamTexts.NotPassedReason(result),
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            [.. result.Parts.OrderBy(p => p.Number).Select(p => new OfficialPartResultLine(
                OfficialExamTexts.PartSummary(p),
                OfficialExamTexts.PartCalculation(p),
                OfficialExamTexts.PartMinimumState(p)))],
            [.. result.Sources.Select(s => new ExamSourceLink(s.Label, s.Url))],
            [.. result.Items.OrderBy(i => i.Order).Select(i => ToLine(i, cases))]);
    }

    private void ShowResult(ExamResult result, int? xpGained)
    {
        StopTimer();
        IsTimeLow = false;
        ScoreText = result.ScoreText;
        IsPassed = result.Passed;
        PassedText = result.Passed ? OfficialExamTexts.Passed : OfficialExamTexts.NotPassed;
        PassScoreText = result.PassScoreText;
        NotPassedReason = result.NotPassedReason;
        BreakdownText = result.BreakdownText;
        NetText = result.NetText;
        UnsureText = result.UnsureText;
        RiskText = result.RiskText;
        PaceText = result.PaceText;
        ProjectionText = result.ProjectionText;
        SlowestText = result.SlowestText;
        PartLines = result.Parts;
        Sources = result.Sources;
        OnPropertyChanged(nameof(PartLines));
        OnPropertyChanged(nameof(Sources));
        OnPropertyChanged(nameof(HasSources));

        // Network latency can put FinishedAt a few seconds past the limit; only a late submission shows more than the limit.
        var duration = TimeSpan.FromMinutes(_durationMinutes);
        var used = TimeSpan.FromTicks(Math.Max(0, (result.FinishedAt - result.StartedAt).Ticks));
        if (!result.SubmittedLate && used > duration)
        {
            used = duration;
        }

        TimeText = MockExamTexts.TimeUsed(used, _durationMinutes);
        IsLate = result.SubmittedLate;
        XpText = xpGained is > 0 ? $"+{xpGained} XP" : string.Empty;
        ResultLines = result.Lines;
        Title = result.Title;

        IsRunning = false;
        IsFinished = true;
        Announce($"{(IsOfficial ? "Examen" : "Simulacro")} entregado. Nota {ScoreText}. {PassedText}.");
    }

    private static string DescribeOption(IReadOnlyList<QuizOptionResponse> allOptions, Guid id)
    {
        var options = allOptions.OrderBy(o => o.Order).Select((o, i) => (o.Id, Letter: ((char)('A' + i)).ToString(), o.Text));
        var option = options.FirstOrDefault(o => o.Id == id);
        return option.Letter is null ? string.Empty : $"{option.Letter}. {option.Text}";
    }

    private static MockExamResultLine ToLine(MockExamResultItem item)
    {
        var yours = item.SelectedOptionId is { } selected ? $"Tu respuesta: {DescribeOption(item.Options, selected)}" : "Sin respuesta";
        return new MockExamResultLine(
            item.Order + 1,
            item.Statement,
            item.Outcome,
            MockExamTexts.Outcome(item.Outcome),
            yours,
            $"Respuesta correcta: {DescribeOption(item.Options, item.CorrectOptionId)}",
            item.Outcome != "Correct",
            item.Explanation,
            $"Fuente: {item.LegalReference}",
            SourceUrl: item.SourceUrl,
            SourceChangeNotice: SourceChangeTexts.NoticeOrNull(item.SourceChangedOn),
            TimeText: item.TimeSpentMs is { } ms ? MockExamTexts.QuestionTime(ms) : null);
    }

    private static MockExamResultLine ToLine(OfficialExamResultItem item, IReadOnlyDictionary<string, string> caseTitles)
    {
        var yours = item.SelectedOptionId is { } selected ? $"Tu respuesta: {DescribeOption(item.Options, selected)}" : "Sin respuesta";
        return new MockExamResultLine(
            item.Number,
            item.Statement,
            item.Outcome,
            OfficialExamTexts.Outcome(item.Outcome),
            yours,
            $"Respuesta correcta: {DescribeOption(item.Options, item.CorrectOptionId)}",
            item.Outcome != "Correct",
            item.Explanation,
            $"Fuente: {item.LegalReference}",
            item.IsReserve,
            item.CaseCode is { } code ? caseTitles.GetValueOrDefault(code) : null,
            string.IsNullOrWhiteSpace(item.OutdatedNote) ? null : OfficialExamTexts.Outdated(item.OutdatedNote),
            item.SourceUrl,
            SourceChangeTexts.NoticeOrNull(item.SourceChangedOn));
    }

    /// <summary>Opens a source of the official exam in the system browser. Only https links are opened.</summary>
    [RelayCommand]
    private async Task OpenSourceAsync(ExamSourceLink source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            ErrorMessage = OfficialExamTexts.SourceOpenFailed;
            return;
        }

        try
        {
            await linkOpener.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            LogOpenSourceFailed(ex, ex.GetType().FullName);
            ErrorMessage = OfficialExamTexts.SourceOpenFailed;
        }
    }

    /// <summary>Opens the link to the legal source of a question in the system browser. Only allowed https links are opened.</summary>
    [RelayCommand]
    private async Task OpenSourceUrlAsync(string? url)
    {
        if (!SourceLinkTexts.TryGetUri(url, out var uri))
        {
            await dialogs.AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
            return;
        }

        try
        {
            await linkOpener.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            LogOpenSourceFailed(ex, ex.GetType().FullName);
            await dialogs.AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
        }
    }
    // ---- Leaving ----

    /// <summary>Back button (toolbar and Android): asks first while the mock exam is in progress.</summary>
    [RelayCommand]
    private async Task ExitAsync()
    {
        // A double tap must not open two dialogs.
        if (_isLeaving)
        {
            return;
        }

        _isLeaving = true;
        try
        {
            if (IsRunning)
            {
                var leave = await dialogs.ConfirmAsync(
                    IsOfficial ? "¿Salir del examen?" : "¿Salir del simulacro?",
                    "No se guardará y no contará.",
                    "Salir",
                    "Seguir");
                if (!leave)
                {
                    return;
                }
            }

            StopTimer();
            await navigation.GoToAsync(Routes.Back);
        }
        finally
        {
            _isLeaving = false;
        }
    }

    /// <summary>"Hacer otro simulacro": back to the list of exercises.</summary>
    [RelayCommand]
    private Task AnotherAsync() => navigation.GoToAsync(Routes.Back);

    [RelayCommand]
    private Task GoHomeAsync() => navigation.GoToAsync(Routes.Root(Routes.Home));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the mock exam ({ExceptionType})")]
    private partial void LogCreateFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open an official exam source ({ExceptionType})")]
    private partial void LogOpenSourceFailed(Exception exception, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not submit the mock exam ({ExceptionType})")]
    private partial void LogSubmitFailed(Exception exception, string? exceptionType);
}