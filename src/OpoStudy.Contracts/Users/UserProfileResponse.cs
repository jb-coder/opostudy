namespace OpoStudy.Contracts.Users;

/// <summary>Profile of the authenticated user. It never includes the Firebase uid.</summary>
/// <param name="Id">Internal user id.</param>
/// <param name="CreatedAt">Moment the account was created (UTC).</param>
/// <param name="ActiveExamId">Exam the user is currently preparing, if any.</param>
/// <param name="DailyGoal">Questions to answer per day.</param>
/// <param name="TimeZone">IANA time zone that defines the user's day.</param>
/// <param name="DesiredRetentionPercent">Target retention (percent) of the spaced review. Defaults to 90 (the server default, <c>Limits.DefaultDesiredRetentionPercent</c>) when an older API omits the field.</param>
public sealed record UserProfileResponse(Guid Id, DateTimeOffset CreatedAt, Guid? ActiveExamId, int DailyGoal, string TimeZone, int DesiredRetentionPercent = 90);