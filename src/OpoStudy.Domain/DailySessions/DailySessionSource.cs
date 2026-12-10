namespace OpoStudy.Domain.DailySessions;

/// <summary>Why a question is in the daily session; the order of the members is the priority.</summary>
public enum DailySessionSource
{
    /// <summary>Spaced review due today.</summary>
    Due,

    /// <summary>Question the user currently has wrong.</summary>
    Mistake,

    /// <summary>Question the user has never answered, from one of the weakest topics.</summary>
    Unseen,

    /// <summary>Already seen question of one of the weakest topics, to fill up the session.</summary>
    Practice,
}
