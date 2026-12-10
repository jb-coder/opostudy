using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.Tests;

/// <summary>Lets a test send the app to the background and bring it back.</summary>
internal sealed class FakeAppLifecycle : IAppLifecycle
{
    public event EventHandler? Stopped;

    public event EventHandler? Resumed;

    public void Stop() => Stopped?.Invoke(this, EventArgs.Empty);

    public void Resume() => Resumed?.Invoke(this, EventArgs.Empty);

    /// <summary>Whether someone is listening, to check the view model unsubscribes when its page disappears.</summary>
    public bool HasListeners => Stopped is not null || Resumed is not null;
}
