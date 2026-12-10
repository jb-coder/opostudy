namespace OpoStudy.Contracts.Progress;

/// <summary>Changes the target retention (percent) used to schedule the spaced review.</summary>
public sealed record UpdateDesiredRetentionRequest(int DesiredRetentionPercent);
