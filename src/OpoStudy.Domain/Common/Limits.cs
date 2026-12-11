namespace OpoStudy.Domain.Common;

/// <summary>Maximum text lengths and counts. The domain validates them and persistence uses them for column sizes.</summary>
public static class Limits
{
    public const int Slug = 100;
    public const int Name = 300;
    public const int Group = 20;
    public const int Statement = 2000;
    public const int OptionText = 1000;
    public const int Explanation = 4000;
    public const int LegalReference = 300;
    public const int Key = 150;
    public const int FirebaseUid = 128;

    public const int CaseStatement = 8000;
    public const int ModelAnswer = 8000;
    public const int CriterionDescription = 500;
    public const int MinCaseParts = 1;
    public const int MaxCaseParts = 10;
    public const int MinCriteriaPerPart = 1;
    public const int MaxCriteriaPerPart = 10;
    public const int MinCriterionPoints = 1;
    public const int MaxCriterionPoints = 10;
    public const int MinCaseQuestions = 5;
    public const int MaxCaseQuestions = 40;
    public const int MinEstimatedMinutes = 5;
    public const int MaxEstimatedMinutes = 240;

    public const int PartAnswer = 8000;
    public const int GradingFeedback = 4000;
    public const int Corrector = 100;
    public const int FailureCode = 100;

    public const int MinOptions = 2;
    public const int MaxOptions = 6;
    public const int MaxQuestionsPerQuiz = 100;
    public const int MaxTopicsPerQuiz = 200;
    public const int MaxQuestionNotesPerUser = 2000;
    public const int MaxMockExamMinutes = 240;
    public const int MaxMockExamScore = 100;

    public const int CallReference = 500;
    public const int SourceLabel = 100;
    public const int SourceUrl = 500;
    public const int LegalNormId = 30;
    public const int LegalNormBlockId = 50;
    public const int PartTitle = 100;
    public const int CaseCode = 5;
    public const int OutdatedNote = 1000;
    public const int MaxOfficialExamSources = 10;
    public const int MaxOfficialExamParts = 5;
    public const int MaxOfficialExamPartQuestions = 200;
    public const int MaxOfficialExamPartScore = 1000;
    public const int MaxOfficialExamPenaltyDivisor = 10;
    public const int MaxOfficialExamQuestionNumber = 999;
    public const int MaxOfficialExamMinutes = 240;

    /// <summary>Most questions of an official exam (ordinary plus reserve); an official exam attempt is not limited by <see cref="MaxQuestionsPerQuiz"/>.</summary>
    public const int MaxOfficialExamQuestions = 200;

    /// <summary>Most results of a question search.</summary>
    public const int MaxSearchResults = 50;

    public const int MinSearchLength = 2;
    public const int MaxSearchLength = 100;

    public const int TimeZone = 64;
    public const int MinDailyGoal = 5;
    public const int MaxDailyGoal = 100;
    public const int DefaultDailyGoal = 10;
    public const string DefaultTimeZone = "Europe/Madrid";
    public const int MinDesiredRetentionPercent = 70;
    public const int MaxDesiredRetentionPercent = 97;
    public const int DefaultDesiredRetentionPercent = 90;
    public const int StreakHistoryDays = 7;
    public const int MaxStreakFreezes = 2;

    /// <summary>Longest date range (both ends included) of the activity statistics.</summary>
    public const int MaxActivityRangeDays = 92;

    /// <summary>Furthest an exam date can be set, in days after today.</summary>
    public const int MaxExamDateDaysAhead = 1095;

    /// <summary>Gradings listed as recent scores in the statistics.</summary>
    public const int RecentScoresCount = 10;

    /// <summary>Oldest time of an answer the server accepts when syncing a quiz taken offline.</summary>
    public static readonly TimeSpan MaxOfflineAge = TimeSpan.FromDays(7);

    /// <summary>Margin after a mock exam deadline within which a submission is not considered late (network delays).</summary>
    public static readonly TimeSpan MockExamSubmissionGrace = TimeSpan.FromMinutes(2);
}