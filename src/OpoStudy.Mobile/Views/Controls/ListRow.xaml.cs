using System.Windows.Input;

using OpoStudy.Mobile.Core.Controls;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Navigable row: icon on PrimaryContainer, bold title, optional detail and chevron. The whole row is the touch target and the reader
/// gets one element described as "Title. Detail".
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
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(ListRow));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(ListRow));

    public static readonly BindableProperty HasDetailProperty =
        BindableProperty.Create(nameof(HasDetail), typeof(bool), typeof(ListRow), false);

    public ListRow()
    {
        InitializeComponent();
        UpdateDescription();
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

    private void UpdateDescription()
    {
        SetValue(HasDetailProperty, !string.IsNullOrWhiteSpace(Detail));
        SemanticProperties.SetDescription(RowBorder, ListRowText.Description(Title, Detail));
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Command is { } command && command.CanExecute(CommandParameter))
        {
            command.Execute(CommandParameter);
        }
    }
}