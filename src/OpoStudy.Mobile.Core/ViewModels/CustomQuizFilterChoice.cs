namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Which questions the custom quiz uses. Exclusive: filters cannot be combined.</summary>
public enum CustomQuizFilterChoice
{
    All,
    Unseen,
    Mistakes,
    DueReview,
    Bookmarked,
}