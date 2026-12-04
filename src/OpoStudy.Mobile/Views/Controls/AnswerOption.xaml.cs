using System.Windows.Input;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// One answer option: letter in a circle, text and, once corrected, an icon plus label ("Correcta", "Tu respuesta"). The whole option is
/// the touch target and the reader gets one node described by <see cref="Description"/> (letter, text and state); on Android it is a
/// clickable, focusable button while the option can be answered, and plain focusable text once answered. While <see cref="Command"/> cannot execute the option is NOT disabled (no dimming, no
/// "desactivado" for the reader): it just stops being clickable and the reader hears it as plain text. The dimming of the options that are
/// neither correct nor chosen comes from <see cref="State"/>.
/// </summary>
public partial class AnswerOption : ContentView
{
    public static readonly BindableProperty LetterProperty =
        BindableProperty.Create(nameof(Letter), typeof(string), typeof(AnswerOption), string.Empty);

    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(AnswerOption), string.Empty);

    public static readonly BindableProperty StateProperty =
        BindableProperty.Create(
            nameof(State),
            typeof(OptionState),
            typeof(AnswerOption),
            OptionState.Neutral,
            propertyChanged: (b, _, _) => ((AnswerOption)b).OnStateChanged());

    public static readonly BindableProperty StateTextProperty =
        BindableProperty.Create(nameof(StateText), typeof(string), typeof(AnswerOption), string.Empty);

    /// <summary>What the screen reader says: letter, text and state. Set by the caller, which owns the wording.</summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(
            nameof(Description),
            typeof(string),
            typeof(AnswerOption),
            string.Empty,
            propertyChanged: (b, _, n) =>
            {
                SemanticProperties.SetDescription((AnswerOption)b, n as string);
                ((AnswerOption)b)._button?.Refresh();
            });

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(
            nameof(Command),
            typeof(ICommand),
            typeof(AnswerOption),
            propertyChanged: (b, _, n) => ((AnswerOption)b).OnCommandChanged(n as ICommand));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(AnswerOption), propertyChanged: (b, _, _) => ((AnswerOption)b).UpdateEnabled());

    public static readonly BindableProperty IsCorrectStateProperty =
        BindableProperty.Create(nameof(IsCorrectState), typeof(bool), typeof(AnswerOption), false);

    public static readonly BindableProperty IsIncorrectStateProperty =
        BindableProperty.Create(nameof(IsIncorrectState), typeof(bool), typeof(AnswerOption), false);

    public static readonly BindableProperty IsSelectedStateProperty =
        BindableProperty.Create(nameof(IsSelectedState), typeof(bool), typeof(AnswerOption), false);

    private readonly CommandWatcher _watcher;
    private NativeButton? _button;

    public AnswerOption()
    {
        _watcher = new CommandWatcher(() => Dispatcher, UpdateEnabled);
        InitializeComponent();
        UpdateEnabled();
        SizeChanged += OnLetterSizeChanged;
        Loaded += (_, _) => _watcher.Load();
        Unloaded += (_, _) => _watcher.Unload();
    }

    /// <summary>
    /// The circle grows and shrinks with the letter (font scale): its diameter is the larger side of the letter measured without limits
    /// (the circle would otherwise clip the measure), never below the minimum size, so it stays a circle at any scale. It runs whenever the
    /// option or the letter changes size, which a font scale change always causes.
    /// </summary>
    private void OnLetterSizeChanged(object? sender, EventArgs e)
    {
        var letter = LetterLabel.Measure(double.PositiveInfinity, double.PositiveInfinity);
        var diameter = Math.Max(LetterCircle.MinimumHeightRequest, Math.Max(letter.Width, letter.Height) + (2 * LetterCircle.StrokeThickness));
        if (Math.Abs(LetterCircle.WidthRequest - diameter) > 0.5)
        {
            LetterCircle.WidthRequest = diameter;
            LetterCircle.HeightRequest = diameter;
        }
    }

    public string Letter
    {
        get => (string)GetValue(LetterProperty);
        set => SetValue(LetterProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public OptionState State
    {
        get => (OptionState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <summary>Visible label of the state ("Correcta", "Tu respuesta").</summary>
    public string StateText
    {
        get => (string)GetValue(StateTextProperty);
        set => SetValue(StateTextProperty, value);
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

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public bool IsCorrectState => (bool)GetValue(IsCorrectStateProperty);

    public bool IsIncorrectState => (bool)GetValue(IsIncorrectStateProperty);

    public bool IsSelectedState => (bool)GetValue(IsSelectedStateProperty);

    private void OnStateChanged()
    {
        SetValue(IsSelectedStateProperty, State == OptionState.Selected);
        SetValue(IsCorrectStateProperty, State == OptionState.Correct);
        SetValue(IsIncorrectStateProperty, State == OptionState.Incorrect);
        _button?.Refresh();
    }

    private void OnCommandChanged(ICommand? newCommand)
    {
        _watcher.SetCommand(newCommand);
        UpdateEnabled();
    }

    private bool CanClick() => Command is { } command && command.CanExecute(CommandParameter);

    /// <summary>The control stays enabled (full contrast); only the native view stops being clickable.</summary>
    private void UpdateEnabled() => _button?.Refresh();

    private void Run()
    {
        if (CanClick() && Command is { } command)
        {
            command.Execute(CommandParameter);
        }
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        _button ??= new NativeButton(() => Description, Run, CanClick);
        _button.Attach(Handler);
    }
}