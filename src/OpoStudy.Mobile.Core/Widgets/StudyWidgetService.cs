using System.Text.Json;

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

    public void SaveDueReviews(int count)
    {
        var snapshot = new DueReviewsSnapshot(Today, Math.Max(count, 0));
        preferences.SetString(DueReviewsKey, JsonSerializer.Serialize(snapshot, WidgetJsonContext.Default.DueReviewsSnapshot));
        updater.RequestUpdate();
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
