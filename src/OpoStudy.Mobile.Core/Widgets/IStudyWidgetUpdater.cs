namespace OpoStudy.Mobile.Core.Widgets;

/// <summary>Asks the system to repaint the study widget.</summary>
public interface IStudyWidgetUpdater
{
    void RequestUpdate();
}

/// <summary>Platforms without a widget, and tests.</summary>
public sealed class NullStudyWidgetUpdater : IStudyWidgetUpdater
{
    public void RequestUpdate()
    {
    }
}
