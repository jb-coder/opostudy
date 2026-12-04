namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Turns a view that reacts to a <see cref="TapGestureRecognizer"/> into a real button for TalkBack and the keyboard: a tap gesture alone
/// is invisible to both (no "botón", no focus, double tap and Enter do nothing). The name is the view's
/// <see cref="SemanticProperties.DescriptionProperty"/>; the action runs the tap gestures' commands. While the view is input transparent or
/// disabled it stays readable but not actionable.
/// </summary>
public sealed class TapButtonBehavior : Behavior<View>
{
    private View? _view;
    private NativeButton? _button;

    protected override void OnAttachedTo(View bindable)
    {
        base.OnAttachedTo(bindable);
        _view = bindable;
        _button = new NativeButton(() => SemanticProperties.GetDescription(bindable) ?? string.Empty, Run, CanClick);
        bindable.HandlerChanged += OnHandlerChanged;
        bindable.PropertyChanged += OnViewPropertyChanged;
        _button.Attach(bindable.Handler);
    }

    protected override void OnDetachingFrom(View bindable)
    {
        bindable.HandlerChanged -= OnHandlerChanged;
        bindable.PropertyChanged -= OnViewPropertyChanged;
        _button?.Attach(null);
        _button = null;
        _view = null;
        base.OnDetachingFrom(bindable);
    }

    private void OnHandlerChanged(object? sender, EventArgs e) => _button?.Attach(_view?.Handler);

    private void OnViewPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(View.InputTransparent) or nameof(View.IsEnabled) or "Description")
        {
            _button?.Refresh();
        }
    }

    private bool CanClick() => _view is { InputTransparent: false, IsEnabled: true };

    private void Run()
    {
        if (_view is null || !CanClick())
        {
            return;
        }

        foreach (var tap in _view.GestureRecognizers.OfType<TapGestureRecognizer>())
        {
            if (tap.Command is { } command && command.CanExecute(tap.CommandParameter))
            {
                command.Execute(tap.CommandParameter);
            }
        }
    }
}