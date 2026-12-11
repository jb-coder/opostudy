using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Views;

namespace OpoStudy.Mobile;

public partial class AppShell : Shell
{
    private readonly INavigationService _navigation;
    private readonly ILogger<AppShell> _logger;

    public AppShell(SessionExpiredHandler sessionExpiredHandler, INavigationService navigation, ILogger<AppShell> logger)
    {
        _navigation = navigation;
        _logger = logger;

        InitializeComponent();

        // home, stats and settings are tabs declared in AppShell.xaml: they must not be registered here too.
        Routing.RegisterRoute(Routes.Register, typeof(RegisterPage));
        Routing.RegisterRoute(Routes.ForgotPassword, typeof(ForgotPasswordPage));
        Routing.RegisterRoute(Routes.Exams, typeof(ExamsPage));
        Routing.RegisterRoute(Routes.Topics, typeof(TopicsPage));
        Routing.RegisterRoute(Routes.CustomQuiz, typeof(CustomQuizPage));
        Routing.RegisterRoute(Routes.Quiz, typeof(QuizPage));
        Routing.RegisterRoute(Routes.Flashcards, typeof(FlashcardsPage));
        Routing.RegisterRoute(Routes.QuizHistory, typeof(QuizHistoryPage));
        Routing.RegisterRoute(Routes.PracticalCases, typeof(PracticalCasesPage));
        Routing.RegisterRoute(Routes.PracticalCase, typeof(PracticalCasePage));
        Routing.RegisterRoute(Routes.Grading, typeof(GradingPage));
        Routing.RegisterRoute(Routes.Gradings, typeof(GradingsPage));
        Routing.RegisterRoute(Routes.ExamDate, typeof(ExamDatePage));
        Routing.RegisterRoute(Routes.MockExams, typeof(MockExamsPage));
        Routing.RegisterRoute(Routes.MockExam, typeof(MockExamPage));
        Routing.RegisterRoute(Routes.NoteEditor, typeof(NoteEditorPage));
        Routing.RegisterRoute(Routes.QuestionNotes, typeof(QuestionNotesPage));
        Routing.RegisterRoute(Routes.QuestionSearch, typeof(QuestionSearchPage));
        Routing.RegisterRoute(Routes.ReviewSheets, typeof(ReviewSheetsPage));
        Routing.RegisterRoute(Routes.ReviewSheet, typeof(ReviewSheetPage));
#if DEBUG
        Routing.RegisterRoute(Routes.StyleGuide, typeof(StyleGuidePage));
#endif

        sessionExpiredHandler.Start();
    }

    /// <summary>On the root of Progress or Settings, back goes to Home instead of closing the app.</summary>
    protected override bool OnBackButtonPressed()
    {
        // The tab route lives on the ShellContent: the ShellSection that wraps it is implicit and gets a generated route.
        var section = CurrentItem?.CurrentItem;
        var route = section?.CurrentItem?.Route;
        var depth = section?.Navigation.NavigationStack.Count ?? 0;

        if (!TabBackNavigation.ShouldGoHome(route, depth))
        {
            return base.OnBackButtonPressed();
        }

        _ = GoHomeAsync();
        return true;
    }

    private async Task GoHomeAsync()
    {
        try
        {
            await _navigation.GoToAsync(Routes.Root(Routes.Home));
        }
        catch (Exception ex)
        {
            // Fire and forget from a synchronous override: log instead of losing the exception.
            LogGoHomeFailed(_logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not go back to Home")]
    private static partial void LogGoHomeFailed(ILogger logger, Exception exception);
}