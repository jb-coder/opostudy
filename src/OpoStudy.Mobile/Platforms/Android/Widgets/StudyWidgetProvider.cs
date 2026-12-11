using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Views;
using Android.Widget;

using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Mobile.Core.Widgets;

namespace OpoStudy.Mobile.Platforms.Android.Widgets;

/// <summary>Home screen widget with the streak, the goal of the day and the due reviews. It only reads local data.</summary>
[BroadcastReceiver(Exported = true, Label = "@string/study_widget_label")]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/study_widget_info")]
public sealed class StudyWidgetProvider : AppWidgetProvider
{
    /// <summary>Intent extra read by <c>MainActivity</c>; only the value <see cref="DailySessionValue"/> is accepted.</summary>
    public const string LaunchExtra = "opostudy.launch";

    public const string DailySessionValue = "daily-session";

    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        if (context is null || appWidgetManager is null || appWidgetIds is null
            || IPlatformApplication.Current?.Services.GetService<StudyWidgetService>() is not { } service)
        {
            return;
        }

        var content = service.GetContent();
        foreach (var id in appWidgetIds)
        {
            using var views = Build(context, content);
            appWidgetManager.UpdateAppWidget(id, views);
        }
    }

    private static RemoteViews Build(Context context, StudyWidgetContent content)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.study_widget);
        views.SetContentDescription(Resource.Id.study_widget_root, content.Description);

        if (!content.SignedIn)
        {
            views.SetViewVisibility(Resource.Id.study_widget_content, ViewStates.Gone);
            views.SetViewVisibility(Resource.Id.study_widget_signed_out, ViewStates.Visible);
            views.SetTextViewText(Resource.Id.study_widget_signed_out, StudyWidgetContent.SignedOutText);
        }
        else
        {
            views.SetViewVisibility(Resource.Id.study_widget_content, ViewStates.Visible);
            views.SetViewVisibility(Resource.Id.study_widget_signed_out, ViewStates.Gone);
            views.SetTextViewText(Resource.Id.study_widget_streak, content.Streak);
            views.SetTextViewText(Resource.Id.study_widget_goal, content.Goal);
            views.SetViewVisibility(Resource.Id.study_widget_goal_done, content.GoalMet ? ViewStates.Visible : ViewStates.Gone);
            views.SetViewVisibility(Resource.Id.study_widget_goal_pending, content.GoalMet ? ViewStates.Gone : ViewStates.Visible);
            views.SetTextViewText(Resource.Id.study_widget_reviews, content.Reviews);
            views.SetTextViewText(Resource.Id.study_widget_reviews_label, content.ReviewsLabel);
        }

        var open = new Intent(context, typeof(MainActivity));
        open.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        if (content.SignedIn)
        {
            open.PutExtra(LaunchExtra, DailySessionValue);
        }

        using var tap = PendingIntent.GetActivity(context, 0, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        views.SetOnClickPendingIntent(Resource.Id.study_widget_root, tap);
        return views;
    }
}
