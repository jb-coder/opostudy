namespace OpoStudy.Mobile.Core.Reminders;

/// <summary>Device-level reminder preferences.</summary>
public sealed record ReminderSettings(bool Enabled, TimeOnly Time)
{
    /// <summary>Time used until the user picks another one.</summary>
    public static readonly TimeOnly DefaultTime = new(20, 0);

    public static ReminderSettings Default { get; } = new(false, DefaultTime);
}