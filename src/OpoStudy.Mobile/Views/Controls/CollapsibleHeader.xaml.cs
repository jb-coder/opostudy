using System.Windows.Input;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Header of a collapsible block: a chevron that points right when collapsed and down when open (no animation) plus the title. The whole
/// header is the touch target; on Android the native view is a clickable, focusable button (TalkBack says "botón") that reads
/// <see cref="Description"/> (title and state), so the reader hears one element such as "Respuesta modelo, plegado".
/// </summary>
public partial class CollapsibleHeader : ContentView
{
    private const double ExpandedRotation = 90d;

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(CollapsibleHeader), string.Empty);

    public static readonly BindableProperty IsExpandedProperty =
        BindableProperty.Create(
            nameof(IsExpanded),
            typeof(bool),
            typeof(CollapsibleHeader),
            false,
            propertyChanged: (b, _, _) => ((CollapsibleHeader)b).UpdateChevron());

    /// <summary>What the screen reader says: title and state ("plegado" / "desplegado"). Set by the caller, which owns the wording.</summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(
            nameof(Description),
            typeof(string),
            typeof(CollapsibleHeader),
            string.Empty,
            propertyChanged: (b, _, n) =>
            {
                SemanticProperties.SetDescription((CollapsibleHeader)b, n as string);
                ((CollapsibleHeader)b)._button?.Refresh();
            });

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(CollapsibleHeader));

    private NativeButton? _button;

    public CollapsibleHeader()
    {
        InitializeComponent();
        UpdateChevron();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        _button ??= new NativeButton(() => Description, Run);
        _button.Attach(Handler);
    }

    private void UpdateChevron()
    {
        ChevronLabel.Rotation = IsExpanded ? ExpandedRotation : 0d;
        _button?.Refresh();
    }

    private void Run()
    {
        if (Command is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}