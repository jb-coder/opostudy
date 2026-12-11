using System.Text.Json;

using OpoStudy.Contracts.Reviews;
using OpoStudy.Mobile.Core.Reminders;

namespace OpoStudy.Mobile.Core.Widgets;

/// <summary>Local data and repaint requests of the study widget. It never uses the network or the token.</summary>
public sealed class StudyWidgetService(
    IReminderStore store,
    IPreferencesStore preferences,
    IStudyWidgetUpdater updater,
    TimeProvider time)
{
    internal const string DueReviewsKey = "widget.due-reviews";

    private DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public void SaveDueReviews(Guid examId, int count)
    {
        var snapshot = new DueReviewsSnapshot(Today, Math.Max(count, 0), examId);
        preferences.SetString(DueReviewsKey, JsonSerializer.Serialize(snapshot, WidgetJsonContext.Default.DueReviewsSnapshot));
        updater.RequestUpdate();
    }

    /// <summary>
    /// Updates the count for the exam the widget already shows. Nothing happens when nobody is signed in or when no exam is
    /// known yet (including snapshots saved before the exam was recorded).
    /// </summary>
    public void UpdateDueReviews(DueReviewSummaryResponse summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if (store.GetSnapshot() is null || ReadDueReviews() is not { ExamId: var examId } || examId == Guid.Empty)
        {
            return;
        }

        SaveDueReviews(examId, summary.Exams.FirstOrDefault(e => e.ExamId == examId)?.Count ?? 0);
    }

    public void Refresh() => updater.RequestUpdate();

    public void OnSignedOut()
    {
        preferences.Remove(DueReviewsKey);
        updater.RequestUpdate();
    }

    public StudyWidgetContent GetContent() => StudyWidgetContent.For(store.GetSnapshot(), ReadDueReviews(), Today);

    private DueReviewsSnapshot? ReadDueReviews()
    {
        var json = preferences.GetString(DueReviewsKey);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, WidgetJsonContext.Default.DueReviewsSnapshot);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
