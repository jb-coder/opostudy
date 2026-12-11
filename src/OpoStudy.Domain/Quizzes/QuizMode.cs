namespace OpoStudy.Domain.Quizzes;

public enum QuizMode
{
    ByTopic,
    Random,

    /// <summary>Review of the questions the user currently has wrong; the topic is optional.</summary>
    Review,

    /// <summary>Timed exercise with penalty for wrong answers; answers are submitted all at once.</summary>
    MockExam,

    /// <summary>Spaced review of the questions due today; the topic is optional.</summary>
    SpacedReview,

    /// <summary>Review of the questions the user bookmarked; the topic is optional.</summary>
    Bookmarks,

    /// <summary>Test of a practical case: every active question of the case, in key order.</summary>
    PracticalCase,

    /// <summary>Test of several topics or with only the questions the user has not answered yet; the topic is optional.</summary>
    Custom,

    /// <summary>Exam of a past call, as it was set; answers are submitted all at once like in a <see cref="MockExam"/>.</summary>
    OfficialExam,

    /// <summary>Session of the day, composed by priority from reviews, mistakes and new questions; no topic.</summary>
    DailySession,

    /// <summary>Retake of another quiz of the user: its active questions, in random order; keeps the topic of the original.</summary>
    Retake,

    /// <summary>Review of the questions the user has a note on; the topic is optional.</summary>
    Notes,

    /// <summary>Quiz over the results of a question search; the topic is optional.</summary>
    Search,
}