namespace OpoStudy.Mobile.Core.Services;

/// <summary>Foreground/background changes of the app window, so time measured on screen can ignore the time spent in the background.</summary>
public interface IAppLifecycle
{
    /// <summary>The app went to the background.</summary>
    event EventHandler? Stopped;

    /// <summary>The app came back to the foreground.</summary>
    event EventHandler? Resumed;
}
