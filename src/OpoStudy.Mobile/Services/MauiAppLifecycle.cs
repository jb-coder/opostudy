using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Services;

/// <summary>Raises <see cref="IAppLifecycle"/> events from the window of the app. <see cref="Attach"/> is called where the window is created.</summary>
internal sealed class MauiAppLifecycle : IAppLifecycle
{
    public event EventHandler? Stopped;

    public event EventHandler? Resumed;

    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        window.Stopped += (_, _) => Stopped?.Invoke(this, EventArgs.Empty);
        window.Resumed += (_, _) => Resumed?.Invoke(this, EventArgs.Empty);
    }
}
