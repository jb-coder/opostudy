using System.Windows.Input;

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

    public static readonly BindableProperty ContextProperty =
        BindableProperty.Create(nameof(Context), typeof(string), typeof(ListRow), string.Empty, propertyChanged: (b, _, _) => ((ListRow)b).UpdateDescription());

    public static readonly BindableProperty HasContextProperty =
        BindableProperty.Create(nameof(HasContext), typeof(bool), typeof(ListRow), false);

    public static readonly BindableProperty TitleMaxLinesProperty =
        BindableProperty.Create(nameof(TitleMaxLines), typeof(int), typeof(ListRow), -1);

    public static readonly BindableProperty DetailMaxLinesProperty =
        BindableProperty.Create(nameof(DetailMaxLines), typeof(int), typeof(ListRow), -1);

    public ListRow()
    {
        _watcher = new CommandWatcher(() => Dispatcher, UpdateEnabled);
        InitializeComponent();
        UpdateDescription();
        UpdateEnabled();
        Loaded += (_, _) => _watcher.Load();
        Unloaded += (_, _) => _watcher.Unload();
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

    /// <summary>Optional small line above the title (e.g. the topic a note belongs to); read first by the screen reader.</summary>
    public string Context
    {
        get => (string)GetValue(ContextProperty);
        set => SetValue(ContextProperty, value);
    }

    public bool HasContext => (bool)GetValue(HasContextProperty);

    /// <summary>Most lines of the title; -1 (default) for no limit. The text is cut with an ellipsis.</summary>
    public int TitleMaxLines
    {
        get => (int)GetValue(TitleMaxLinesProperty);
        set => SetValue(TitleMaxLinesProperty, value);
    }

    /// <summary>Most lines of the detail; -1 (default) for no limit. The text is cut with an ellipsis.</summary>
    public int DetailMaxLines
    {
        get => (int)GetValue(DetailMaxLinesProperty);
        set => SetValue(DetailMaxLinesProperty, value);
    }

    private readonly CommandWatcher _watcher;

    private void UpdateDescription()
    {
        SetValue(HasDetailProperty, !string.IsNullOrWhiteSpace(Detail));
        SetValue(HasContextProperty, !string.IsNullOrWhiteSpace(Context));

        // The description goes on the row itself: it is the native, clickable view that TalkBack focuses.
        SemanticProperties.SetDescription(this, FullDescription());
        _button?.Refresh();
    }

    /// <summary>"Context. Title. Detail": what the reader says for the row.</summary>
    private string FullDescription()
    {
        var description = ListRowText.Description(Title, Detail);
        return string.IsNullOrWhiteSpace(Context) ? description : ListRowText.Description(Context, description);
    }

    private void OnCommandChanged(ICommand? newCommand)
    {
        _watcher.SetCommand(newCommand);
        UpdateEnabled();
    }

    /// <summary>A row without a command, or whose command cannot execute, is disabled: not clickable and dimmed by the Disabled visual state.</summary>
    private void UpdateEnabled()
    {
        IsEnabled = Command is { } command && command.CanExecute(CommandParameter);
        _button?.Refresh();
    }

    private void Run()
    {
        if (IsEnabled && Command is { } command && command.CanExecute(CommandParameter))
        {
            command.Execute(CommandParameter);
        }
    }

    private NativeButton? _button;

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        _button ??= new NativeButton(() => FullDescription(), Run);
        _button.Attach(Handler);
    }
}
