using System.Windows.Input;

#if ANDROID
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
#endif

using OpoStudy.Mobile.Core.Controls;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Navigable row: icon on PrimaryContainer, bold title, optional detail and chevron. The whole row is the touch target and the reader
/// gets one element described as "Title. Detail". On Android the native view is a clickable, focusable button (TalkBack says "botón" and
/// double tap runs the command). The row is disabled and dimmed while <see cref="Command"/> cannot execute.
/// </summary>
public partial class ListRow : ContentView
{
    public static readonly BindableProperty IconProperty =
        BindableProperty.Create(nameof(Icon), typeof(string), typeof(ListRow), string.Empty);

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(ListRow), string.Empty, propertyChanged: (b, _, _) => ((ListRow)b).UpdateDescription());

    public static readonly BindableProperty DetailProperty =
        BindableProperty.Create(nameof(Detail), typeof(string), typeof(ListRow), string.Empty, propertyChanged: (b, _, _) => ((ListRow)b).UpdateDescription());

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(
            nameof(Command),
            typeof(ICommand),
            typeof(ListRow),
            propertyChanged: (b, _, n) => ((ListRow)b).OnCommandChanged(n as ICommand));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(ListRow), propertyChanged: (b, _, _) => ((ListRow)b).UpdateEnabled());

    public static readonly BindableProperty HasDetailProperty =
        BindableProperty.Create(nameof(HasDetail), typeof(bool), typeof(ListRow), false);

    public ListRow()
    {
        InitializeComponent();
        UpdateDescription();
        UpdateEnabled();
        Loaded += (_, _) =>
        {
            _loaded = true;
            Subscribe(Command);
        };
        Unloaded += (_, _) =>
        {
            _loaded = false;
            Unsubscribe();
        };
    }

    /// <summary>Codepoint of the <c>Icons</c> font, e.g. <c>{x:Static res:Icons.Quiz}</c>.</summary>
    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Detail
    {
        get => (string)GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public bool HasDetail => (bool)GetValue(HasDetailProperty);

    private bool _loaded;

    /// <summary>The command whose <c>CanExecuteChanged</c> this row is currently subscribed to; null while unloaded.</summary>
    private ICommand? _subscribedCommand;

    private void UpdateDescription()
    {
        SetValue(HasDetailProperty, !string.IsNullOrWhiteSpace(Detail));

        // The description goes on the row itself: it is the native, clickable view that TalkBack focuses.
        SemanticProperties.SetDescription(this, ListRowText.Description(Title, Detail));
    }

    private void OnCommandChanged(ICommand? newCommand)
    {
        Unsubscribe();
        if (_loaded)
        {
            Subscribe(newCommand);
        }

        UpdateEnabled();
    }

    private void Subscribe(ICommand? command)
    {
        Unsubscribe();
        if (command is null)
        {
            return;
        }

        command.CanExecuteChanged += OnCanExecuteChanged;
        _subscribedCommand = command;
        UpdateEnabled();
    }

    private void Unsubscribe()
    {
        if (_subscribedCommand is null)
        {
            return;
        }

        _subscribedCommand.CanExecuteChanged -= OnCanExecuteChanged;
        _subscribedCommand = null;
    }

    private void OnCanExecuteChanged(object? sender, EventArgs e)
    {
        // CanExecuteChanged can be raised from any thread.
        if (Dispatcher.IsDispatchRequired)
        {
            Dispatcher.Dispatch(UpdateEnabled);
        }
        else
        {
            UpdateEnabled();
        }
    }

    /// <summary>A row without a command, or whose command cannot execute, is disabled: not clickable and dimmed by the Disabled visual state.</summary>
    private void UpdateEnabled() => IsEnabled = Command is { } command && command.CanExecute(CommandParameter);

    private void Run()
    {
        if (IsEnabled && Command is { } command && command.CanExecute(CommandParameter))
        {
            command.Execute(CommandParameter);
        }
    }

#if ANDROID
    private Android.Views.View? _native;

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (_native is not null)
        {
            _native.Click -= OnNativeClick;
            _native = null;
        }

        if (Handler?.PlatformView is not Android.Views.View view)
        {
            return;
        }

        _native = view;
        view.Clickable = true;
        view.Focusable = true;
        view.Click += OnNativeClick;
        ViewCompat.SetAccessibilityDelegate(view, new ButtonAccessibilityDelegate(this));
    }

    private void OnNativeClick(object? sender, EventArgs e) => Run();

    /// <summary>
    /// Exposes the row to TalkBack as a button: it announces "botón" and offers the click action. The description is read from the row
    /// each time the node is built, because rows whose Title and Detail are set only in XAML got it before the handler existed and the
    /// native view ended up without it.
    /// </summary>
    private sealed class ButtonAccessibilityDelegate(ListRow row) : AccessibilityDelegateCompat
    {
        public override void OnInitializeAccessibilityNodeInfo(Android.Views.View? host, AccessibilityNodeInfoCompat? info)
        {
            base.OnInitializeAccessibilityNodeInfo(host, info);
            if (info is null)
            {
                return;
            }

            info.ContentDescription = ListRowText.Description(row.Title, row.Detail);
            info.ClassName = "android.widget.Button";
            info.Clickable = true;
            info.AddAction(AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick);
        }
    }
#endif
}