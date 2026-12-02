using System.Windows.Input;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Keeps a control informed of <c>CanExecuteChanged</c> of its command, subscribed only while the control is loaded (no leaks) and
/// calling back on the UI thread.
/// </summary>
internal sealed class CommandWatcher(Func<IDispatcher> dispatcher, Action changed)
{
    private bool _loaded;
    private ICommand? _command;
    private ICommand? _subscribed;

    /// <summary>Sets the command to watch (call when the bindable property changes).</summary>
    public void SetCommand(ICommand? command)
    {
        _command = command;
        Unsubscribe();
        if (_loaded)
        {
            Subscribe();
        }
    }

    public void Load()
    {
        _loaded = true;
        Subscribe();
    }

    public void Unload()
    {
        _loaded = false;
        Unsubscribe();
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (_command is null)
        {
            return;
        }

        _command.CanExecuteChanged += OnCanExecuteChanged;
        _subscribed = _command;
        // The command may have changed state while the control was unloaded.
        changed();
    }

    private void Unsubscribe()
    {
        if (_subscribed is null)
        {
            return;
        }

        _subscribed.CanExecuteChanged -= OnCanExecuteChanged;
        _subscribed = null;
    }

    private void OnCanExecuteChanged(object? sender, EventArgs e)
    {
        // CanExecuteChanged can be raised from any thread.
        var d = dispatcher();
        if (d.IsDispatchRequired)
        {
            d.Dispatch(changed);
        }
        else
        {
            changed();
        }
    }
}
