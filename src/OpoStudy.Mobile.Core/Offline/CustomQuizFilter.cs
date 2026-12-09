namespace OpoStudy.Mobile.Core.Offline;

/// <summary>Which questions an offline custom quiz uses.</summary>
public enum CustomQuizFilter
{
    /// <summary>Every cached question of the chosen topics.</summary>
    All,

    /// <summary>Only the questions the user has not answered yet.</summary>
    Unseen,

    /// <summary>Only the questions the user currently has wrong.</summary>
    Mistakes,
}
