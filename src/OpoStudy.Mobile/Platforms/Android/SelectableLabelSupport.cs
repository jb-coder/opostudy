using Microsoft.Maui.Handlers;

using OpoStudy.Mobile.Views.Controls;

namespace OpoStudy.Mobile;

/// <summary>MAUI has no property to select the text of a <see cref="Label"/>; <see cref="SelectableLabel"/> opts in on Android.</summary>
internal static class SelectableLabelSupport
{
    public static void Register() =>
        LabelHandler.Mapper.AppendToMapping(nameof(SelectableLabel), static (handler, view) =>
        {
            if (view is SelectableLabel)
            {
                handler.PlatformView.SetTextIsSelectable(true);
            }
        });
}
