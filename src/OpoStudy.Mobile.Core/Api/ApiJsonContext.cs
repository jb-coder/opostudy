using System.Text.Json;
using System.Text.Json.Serialization;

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

namespace OpoStudy.Mobile.Core.Api;

/// <summary>
/// Source-generated JSON metadata for the API contracts (Refit 17 does not use reflection-based JSON).
/// Add every DTO the app sends or receives here.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VersionResponse))]
[JsonSerializable(typeof(AppVersionResponse))]
[JsonSerializable(typeof(UserProfileResponse))]
[JsonSerializable(typeof(IReadOnlyList<ExamResponse>))]
[JsonSerializable(typeof(IReadOnlyList<TopicResponse>))]
[JsonSerializable(typeof(MistakeSummaryResponse))]
[JsonSerializable(typeof(AnsweredQuestionsResponse))]
[JsonSerializable(typeof(IReadOnlyList<QuizSummaryResponse>))]
[JsonSerializable(typeof(CreateQuizRequest))]
[JsonSerializable(typeof(FlashcardDeckResponse))]
[JsonSerializable(typeof(FlashcardReviewRequest))]
[JsonSerializable(typeof(FlashcardReviewResponse))]
[JsonSerializable(typeof(CreateQuestionReportRequest))]
[JsonSerializable(typeof(SaveQuestionNoteRequest))]
[JsonSerializable(typeof(QuestionNoteResponse))]
[JsonSerializable(typeof(QuestionSearchResponse))]
[JsonSerializable(typeof(QuestionSearchResultResponse))]
[JsonSerializable(typeof(QuestionSearchOptionResponse))]
[JsonSerializable(typeof(IReadOnlyList<QuestionNoteResponse>))]
[JsonSerializable(typeof(QuizResponse))]
[JsonSerializable(typeof(SubmitAnswerRequest))]
[JsonSerializable(typeof(AnswerFeedbackResponse))]
[JsonSerializable(typeof(DueReviewSummaryResponse))]
[JsonSerializable(typeof(StreakResponse))]
[JsonSerializable(typeof(LevelResponse))]
[JsonSerializable(typeof(UpdateDailyGoalRequest))]
[JsonSerializable(typeof(UpdateTimeZoneRequest))]
[JsonSerializable(typeof(UpdateDesiredRetentionRequest))]
[JsonSerializable(typeof(OfflineContentResponse))]
[JsonSerializable(typeof(ReviewSheetResponse))]
[JsonSerializable(typeof(ReviewSheetSectionResponse))]
[JsonSerializable(typeof(ReviewSheetRowResponse))]
[JsonSerializable(typeof(SyncQuizRequest))]
[JsonSerializable(typeof(SyncQuizResponse))]
[JsonSerializable(typeof(IReadOnlyList<PracticalCaseSummaryResponse>))]
[JsonSerializable(typeof(PracticalCaseResponse))]
[JsonSerializable(typeof(QuizPracticalCaseResponse))]
[JsonSerializable(typeof(SubmitGradingRequest))]
[JsonSerializable(typeof(GradingResponse))]
[JsonSerializable(typeof(IReadOnlyList<GradingSummaryResponse>))]
[JsonSerializable(typeof(GradingQuotaResponse))]
[JsonSerializable(typeof(StatsResponse))]
[JsonSerializable(typeof(ActivityResponse))]
[JsonSerializable(typeof(StudyPlanResponse))]
[JsonSerializable(typeof(DailySessionResponse))]
[JsonSerializable(typeof(UpdateExamDateRequest))]
[JsonSerializable(typeof(IReadOnlyList<ExamExerciseResponse>))]
[JsonSerializable(typeof(CreateMockExamRequest))]
[JsonSerializable(typeof(MockExamResponse))]
[JsonSerializable(typeof(SubmitMockExamRequest))]
[JsonSerializable(typeof(SubmitMockExamResponse))]
[JsonSerializable(typeof(MockExamResultResponse))]
[JsonSerializable(typeof(IReadOnlyList<OfficialExamSummaryResponse>))]
[JsonSerializable(typeof(OfficialExamAttemptResponse))]
[JsonSerializable(typeof(SubmitOfficialExamResponse))]
[JsonSerializable(typeof(OfficialExamResultResponse))]
public sealed partial class ApiJsonContext : JsonSerializerContext;