namespace OpoStudy.Contracts.DailySessions;

/// <summary>Preview of today's study session of an exam: size, breakdown by origin and the questions in quiz order. It never includes answers.</summary>
/// <param name="ExamId">Exam of the session.</param>
/// <param name="Today">Today in the user's time zone.</param>
/// <param name="Size">Target size of the session (at least the daily goal).</param>
/// <param name="QuestionCount">Questions of the session (at most <paramref name="Size"/>; 0 if the exam has no active questions).</param>
/// <param name="DueCount">Spaced reviews due.</param>
/// <param name="MistakeCount">Pending mistakes.</param>
/// <param name="UnseenCount">Questions never answered, from the weakest topics.</param>
/// <param name="PracticeCount">Already seen questions added to fill up the session.</param>
/// <param name="DailyGoal">Daily goal of the user.</param>
/// <param name="AnsweredToday">Questions answered today.</param>
/// <param name="GoalMetToday">Whether today's goal is already met.</param>
/// <param name="Items">Questions in quiz order (the offline copy of the app is built from them).</param>
public sealed record DailySessionResponse(
    Guid ExamId,
    DateOnly Today,
    int Size,
    int QuestionCount,
    int DueCount,
    int MistakeCount,
    int UnseenCount,
    int PracticeCount,
    int DailyGoal,
    int AnsweredToday,
    bool GoalMetToday,
    IReadOnlyList<DailySessionItemResponse> Items);

/// <summary>A question of the daily session. <c>Source</c> is the name of the origin: Due, Mistake, Unseen or Practice.</summary>
public sealed record DailySessionItemResponse(Guid QuestionId, Guid TopicId, string Source);
