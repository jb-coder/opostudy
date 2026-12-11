namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>The time spent on a practical case (or on its test) kept on the device until it is submitted.</summary>
public sealed record PracticalCaseClock(int ElapsedSeconds, bool CountdownEnabled, DateTimeOffset SavedAt);
