namespace OpoStudy.Mobile.Core.Navigation;

/// <summary>Shell route names shared between ViewModels and the app shell.</summary>
public static class Routes
{
    public const string Startup = "startup";
    public const string Login = "login";
    public const string Register = "register";
    public const string ForgotPassword = "forgot-password";
    public const string UpdateRequired = "update-required";
    public const string Home = "home";
    public const string StyleGuide = "styleguide";
    public const string Settings = "settings";
    public const string Exams = "exams";
    public const string Topics = "topics";
    public const string CustomQuiz = "custom-quiz";
    public const string Quiz = "quiz";
    public const string Flashcards = "flashcards";
    public const string QuizHistory = "quiz-history";
    public const string PracticalCases = "practical-cases";
    public const string PracticalCase = "practical-case";
    public const string Grading = "grading";
    public const string Gradings = "gradings";
    public const string Stats = "stats";
    public const string ExamDate = "exam-date";
    public const string MockExams = "mock-exams";
    public const string MockExam = "mock-exam";
    public const string NoteEditor = "note-editor";
    public const string QuestionNotes = "question-notes";
    public const string QuestionSearch = "question-search";
    public const string ReviewSheets = "review-sheets";
    public const string ReviewSheet = "review-sheet";

    /// <summary>Relative route that pops the current page.</summary>
    public const string Back = "..";

    /// <summary>Absolute route (replaces the navigation stack) to a top-level page.</summary>
    public static string Root(string route) => $"//{route}";
}