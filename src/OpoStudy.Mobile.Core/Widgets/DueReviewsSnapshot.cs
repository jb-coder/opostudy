namespace OpoStudy.Mobile.Core.Widgets;

/// <summary>Local copy of the number of reviews due for the selected exam, read by the widget without network access.</summary>
public sealed record DueReviewsSnapshot(DateOnly Date, int Count, Guid ExamId);
