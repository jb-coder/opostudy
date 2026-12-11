using OpoStudy.Contracts.Progress;

using OpoStudy.Mobile.Core.Widgets;

namespace OpoStudy.Mobile.Core.Reminders;

/// <summary>Orchestrates the reminder settings, the progress snapshot and the platform alarm.</summary>
public sealed class ReminderService(IReminderStore store, IReminderScheduler scheduler, TimeProvider time, StudyWidgetService widget)
{
    public bool IsSupported => scheduler.IsSupported;

    public ReminderSettings Settings => store.GetSettings();

    private DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public void UpdateFromStreak(StreakResponse streak)
    {
        ArgumentNullException.ThrowIfNull(streak);
        store.SaveSnapshot(new ReminderSnapshot(Today, streak.AnsweredToday, streak.DailyGoal, streak.GoalMetToday, streak.CurrentStreak));
        widget.Refresh();
    }

    public void UpdateFromProgress(DailyProgressResponse progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        var today = Today;
        var previous = store.GetSnapshot();
        var alreadyMet = previous is { GoalMetToday: true } && previous.Date == today;
        var met = progress.GoalMetNow || progress.AnsweredToday >= progress.DailyGoal || alreadyMet;
        store.SaveSnapshot(new ReminderSnapshot(today, progress.AnsweredToday, progress.DailyGoal, met, progress.CurrentStreak));
        widget.Refresh();
    }

    /// <summary>Asks for the permission and, if granted, turns the reminder on. Nothing is saved when denied.</summary>
    public async Task<bool> EnableAsync(TimeOnly at)
    {
        if (!scheduler.IsSupported || !await scheduler.RequestPermissionAsync())
        {
            return false;
        }

        store.SaveSettings(new ReminderSettings(true, at));
        ScheduleNext(at);
        return true;
    }

    public void Disable()
    {
        store.SaveSettings(store.GetSettings() with { Enabled = false });
        scheduler.Cancel();
    }

    /// <summary>Any time is valid; it is saved without seconds.</summary>
    public void ChangeTime(TimeOnly at)
    {
        at = new TimeOnly(at.Hour, at.Minute);
        var settings = store.GetSettings() with { Time = at };
        store.SaveSettings(settings);
        if (settings.Enabled)
        {
            ScheduleNext(at);
        }
    }

    /// <summary>Re-programs the alarm when the reminder is on (idempotent).</summary>
    public void EnsureScheduled()
    {
        var settings = store.GetSettings();
        if (settings.Enabled && !store.GetSuspended() && scheduler.IsSupported)
        {
            ScheduleNext(settings.Time);
        }
    }

    /// <summary>
    /// Stops reminders, drops the snapshot so another account never sees stale data and suspends scheduling until
    /// <see cref="OnSignedIn"/>. Settings are kept (they belong to the device).
    /// </summary>
    public void OnSignedOut()
    {
        scheduler.Cancel();
        store.ClearSnapshot();
        store.SetSuspended(true);
        widget.OnSignedOut();
    }

    /// <summary>Lifts the suspension and re-programs the alarm when the reminder is on.</summary>
    public void OnSignedIn()
    {
        store.SetSuspended(false);
        EnsureScheduled();
    }

    /// <summary>
    /// Decides what to do when the alarm fires: records the day, programs the next alarm and returns the message to show,
    /// or <c>null</c> when nothing must be shown (suspended, off or goal met).
    /// </summary>
    public ReminderMessage? OnAlarmFired(DateTimeOffset now)
    {
        if (store.GetSuspended() || !store.GetSettings().Enabled)
        {
            return null;
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, time.LocalTimeZone).DateTime);
        store.SaveLastFiredOn(today);
        EnsureScheduled();
        return ReminderMessages.For(store.GetSnapshot(), today);
    }

    private void ScheduleNext(TimeOnly at) =>
        scheduler.Schedule(ReminderSchedule.NextTrigger(time.GetUtcNow(), at, time.LocalTimeZone, store.GetLastFiredOn()));
}