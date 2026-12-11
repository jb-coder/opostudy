using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Gradings;
using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.PracticalCases;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Questions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Reviews;
using OpoStudy.Contracts.Stats;
using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Contracts.SystemInfo;
using OpoStudy.Contracts.Users;

using Refit;

namespace OpoStudy.Mobile.Core.Api;

/// <summary>Typed client for the OpoStudy API.</summary>
public interface IOpoStudyApi
{
    [Get("/api/v1/version")]
    Task<VersionResponse> GetVersionAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/app-version")]
    Task<AppVersionResponse> GetAppVersionAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/me")]
    Task<UserProfileResponse> GetMeAsync(CancellationToken cancellationToken = default);

    [Delete("/api/v1/me")]
    Task DeleteMeAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/exams")]
    Task<IReadOnlyList<ExamResponse>> GetExamsAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/topics")]
    Task<IReadOnlyList<TopicResponse>> GetTopicsAsync(Guid examId, CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/offline-content")]
    Task<IApiResponse<OfflineContentResponse>> GetOfflineContentAsync(
        Guid examId,
        [Header("If-None-Match")] string? ifNoneMatch,
        CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/mistakes")]
    Task<MistakeSummaryResponse> GetMistakesAsync(Guid examId, CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/answered-questions")]
    Task<AnsweredQuestionsResponse> GetAnsweredQuestionsAsync(Guid examId, CancellationToken cancellationToken = default);

    [Put("/api/v1/questions/{questionId}/bookmark")]
    Task BookmarkQuestionAsync(Guid questionId, CancellationToken cancellationToken = default);

    [Delete("/api/v1/questions/{questionId}/bookmark")]
    Task UnbookmarkQuestionAsync(Guid questionId, CancellationToken cancellationToken = default);

    /// <summary>All the notes of the user (spec 0069).</summary>
    [Get("/api/v1/question-notes")]
    Task<IReadOnlyList<QuestionNoteResponse>> GetQuestionNotesAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves (or, with empty text, deletes) the note; <c>200</c> returns the stored note, <c>204</c> means no note remains.</summary>
    [Put("/api/v1/questions/{questionId}/note")]
    Task<IApiResponse<QuestionNoteResponse>> SaveQuestionNoteAsync(Guid questionId, [Body] SaveQuestionNoteRequest request, CancellationToken cancellationToken = default);

    /// <summary>Full-text search of the active topic questions of an exam (spec 0071).</summary>
    [Get("/api/v1/exams/{examId}/questions/search")]
    Task<QuestionSearchResponse> SearchQuestionsAsync(Guid examId, [Query] string q, CancellationToken cancellationToken = default);

    [Post("/api/v1/questions/{questionId}/reports")]
    Task ReportQuestionAsync(Guid questionId, [Body] CreateQuestionReportRequest request, CancellationToken cancellationToken = default);

    /// <summary>Flashcard deck (spec 0068) of the exam, or of <paramref name="topicId"/> if given.</summary>
    [Get("/api/v1/exams/{examId}/flashcards")]
    Task<FlashcardDeckResponse> GetFlashcardsAsync(Guid examId, FlashcardSource source, Guid? topicId, int count, CancellationToken cancellationToken = default);

    /// <summary>Rates a flashcard: knew it or not.</summary>
    [Post("/api/v1/flashcards/reviews")]
    Task<FlashcardReviewResponse> ReviewFlashcardAsync([Body] FlashcardReviewRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/reviews/due")]
    Task<DueReviewSummaryResponse> GetDueReviewsAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/quizzes")]
    Task<IReadOnlyList<QuizSummaryResponse>> GetQuizzesAsync(int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Quizzes of the history; with <paramref name="startedOnly"/>, only those with at least one answer.</summary>
    [Get("/api/v1/quizzes")]
    Task<IReadOnlyList<QuizSummaryResponse>> GetQuizzesAsync(int skip, int take, bool startedOnly, CancellationToken cancellationToken = default);

    [Post("/api/v1/quizzes")]
    Task<QuizResponse> CreateQuizAsync([Body] CreateQuizRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/quizzes/{quizId}")]
    Task<QuizResponse> GetQuizAsync(Guid quizId, CancellationToken cancellationToken = default);

    /// <summary>Creates a <c>Retake</c> quiz with the active questions of one of the user's quizzes, shuffled.</summary>
    [Post("/api/v1/quizzes/{quizId}/retake")]
    Task<QuizResponse> RetakeQuizAsync(Guid quizId, CancellationToken cancellationToken = default);

    [Post("/api/v1/quizzes/{quizId}/answers")]
    Task<AnswerFeedbackResponse> SubmitAnswerAsync(Guid quizId, [Body] SubmitAnswerRequest request, CancellationToken cancellationToken = default);

    [Post("/api/v1/quizzes/sync")]
    Task<SyncQuizResponse> SyncQuizAsync([Body] SyncQuizRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/exercises")]
    Task<IReadOnlyList<ExamExerciseResponse>> GetExercisesAsync(Guid examId, CancellationToken cancellationToken = default);

    [Post("/api/v1/mock-exams")]
    Task<MockExamResponse> CreateMockExamAsync([Body] CreateMockExamRequest request, CancellationToken cancellationToken = default);

    [Post("/api/v1/mock-exams/{id}/submission")]
    Task<SubmitMockExamResponse> SubmitMockExamAsync(Guid id, [Body] SubmitMockExamRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/mock-exams/{id}/result")]
    Task<MockExamResultResponse> GetMockExamResultAsync(Guid id, CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/official-exams")]
    Task<IReadOnlyList<OfficialExamSummaryResponse>> GetOfficialExamsAsync(Guid examId, CancellationToken cancellationToken = default);

    [Post("/api/v1/official-exams/{officialExamId}/attempts")]
    Task<OfficialExamAttemptResponse> StartOfficialExamAsync(Guid officialExamId, CancellationToken cancellationToken = default);

    [Post("/api/v1/official-exam-attempts/{attemptId}/submission")]
    Task<SubmitOfficialExamResponse> SubmitOfficialExamAsync(Guid attemptId, [Body] SubmitMockExamRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/official-exam-attempts/{attemptId}/result")]
    Task<OfficialExamResultResponse> GetOfficialExamResultAsync(Guid attemptId, CancellationToken cancellationToken = default);

    [Get("/api/v1/me/streak")]
    Task<StreakResponse> GetStreakAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/me/level")]
    Task<LevelResponse> GetLevelAsync(CancellationToken cancellationToken = default);

    [Post("/api/v1/me/streak-freezes")]
    Task<StreakResponse> BuyStreakFreezeAsync(CancellationToken cancellationToken = default);

    [Put("/api/v1/me/daily-goal")]
    Task<StreakResponse> UpdateDailyGoalAsync([Body] UpdateDailyGoalRequest request, CancellationToken cancellationToken = default);

    [Put("/api/v1/me/time-zone")]
    Task UpdateTimeZoneAsync([Body] UpdateTimeZoneRequest request, CancellationToken cancellationToken = default);

    [Put("/api/v1/me/desired-retention")]
    Task UpdateDesiredRetentionAsync([Body] UpdateDesiredRetentionRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/exams/{examId}/practical-cases")]
    Task<IReadOnlyList<PracticalCaseSummaryResponse>> GetPracticalCasesAsync(Guid examId, CancellationToken cancellationToken = default);

    [Get("/api/v1/practical-cases/{id}")]
    Task<PracticalCaseResponse> GetPracticalCaseAsync(Guid id, CancellationToken cancellationToken = default);

    [Post("/api/v1/practical-cases/{id}/quizzes")]
    Task<QuizResponse> CreatePracticalCaseQuizAsync(Guid id, CancellationToken cancellationToken = default);

    [Post("/api/v1/practical-cases/{id}/gradings")]
    Task<GradingResponse> SubmitGradingAsync(Guid id, [Body] SubmitGradingRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/gradings/{id}")]
    Task<GradingResponse> GetGradingAsync(Guid id, CancellationToken cancellationToken = default);

    [Get("/api/v1/gradings")]
    Task<IReadOnlyList<GradingSummaryResponse>> GetGradingsAsync(int skip, int take, CancellationToken cancellationToken = default);

    [Get("/api/v1/me/grading-quota")]
    Task<GradingQuotaResponse> GetGradingQuotaAsync(CancellationToken cancellationToken = default);

    [Get("/api/v1/me/stats")]
    Task<StatsResponse> GetStatsAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Days with activity from <paramref name="startDate"/> to <paramref name="endDate"/>, both inclusive. Dates go as ISO (<c>yyyy-MM-dd</c>): the Refit default is not ISO.</summary>
    [Get("/api/v1/me/activity")]
    Task<ActivityResponse> GetActivityAsync(
        [Query(Format = "yyyy-MM-dd"), AliasAs("from")] DateOnly startDate,
        [Query(Format = "yyyy-MM-dd"), AliasAs("to")] DateOnly endDate,
        CancellationToken cancellationToken = default);

    [Get("/api/v1/me/exams/{examId}/study-plan")]
    Task<StudyPlanResponse> GetStudyPlanAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Preview of today's study session ("Estudiar hoy") of the exam.</summary>
    [Get("/api/v1/me/exams/{examId}/daily-session")]
    Task<DailySessionResponse> GetDailySessionAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Creates the quiz of today's study session of the exam.</summary>
    [Post("/api/v1/me/exams/{examId}/daily-session")]
    Task<QuizResponse> CreateDailySessionAsync(Guid examId, CancellationToken cancellationToken = default);

    [Put("/api/v1/me/exams/{examId}/exam-date")]
    Task<StudyPlanResponse> UpdateExamDateAsync(Guid examId, [Body] UpdateExamDateRequest request, CancellationToken cancellationToken = default);

    [Delete("/api/v1/me/exams/{examId}/exam-date")]
    Task DeleteExamDateAsync(Guid examId, CancellationToken cancellationToken = default);
}
