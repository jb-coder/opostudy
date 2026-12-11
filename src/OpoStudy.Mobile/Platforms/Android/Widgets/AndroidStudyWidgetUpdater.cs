using Android.Appwidget;
using Android.Content;

using OpoStudy.Mobile.Core.Widgets;

namespace OpoStudy.Mobile.Platforms.Android.Widgets;

/// <summary>Asks the launcher to repaint the study widget; nothing happens when none is placed.</summary>
public sealed class AndroidStudyWidgetUpdater : IStudyWidgetUpdater
{
    public void RequestUpdate()
    {
        var context = global::Android.App.Application.Context;
        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null)
        {
            return;
        }

        using var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(StudyWidgetProvider)));
        var ids = manager.GetAppWidgetIds(component);
        if (ids is null || ids.Length == 0)
        {
            return;
        }

        using var intent = new Intent(context, typeof(StudyWidgetProvider));
        intent.SetAction(AppWidgetManager.ActionAppwidgetUpdate);
        intent.PutExtra(AppWidgetManager.ExtraAppwidgetIds, ids);
        context.SendBroadcast(intent);
    }
}
