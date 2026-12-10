using System.Windows.Input;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Optional "Seguro" / "Dudo" toggle. <see cref="Confidence"/> is the marked choice (<c>Sure</c>, <c>Unsure</c> or <c>null</c>);
/// tapping a button runs <see cref="ToggleCommand"/> with the choice name and the owner updates <see cref="Confidence"/>.
/// </summary>
public partial class ConfidencePicker : ContentView
{
    public static readonly BindableProperty ConfidenceProperty =
        BindableProperty.Create(
            nameof(Confidence),
            typeof(string),
            typeof(ConfidencePicker),
            null,
            propertyChanged: (b, _, _) => ((ConfidencePicker)b).Refresh());

    public static readonly BindableProperty ToggleCommandProperty =
        BindableProperty.Create(nameof(ToggleCommand), typeof(ICommand), typeof(ConfidencePicker));

    public ConfidencePicker()
    {
        InitializeComponent();
        Refresh();
    }

    public string? Confidence
    {
        get => (string?)GetValue(ConfidenceProperty);
        set => SetValue(ConfidenceProperty, value);
    }

    public ICommand? ToggleCommand
    {
        get => (ICommand?)GetValue(ToggleCommandProperty);
        set => SetValue(ToggleCommandProperty, value);
    }

    private void OnSureClicked(object? sender, EventArgs e) => Toggle(ConfidenceChoice.Sure);

    private void OnUnsureClicked(object? sender, EventArgs e) => Toggle(ConfidenceChoice.Unsure);

    private void Toggle(string choice)
    {
        if (ToggleCommand is { } command && command.CanExecute(choice))
        {
            command.Execute(choice);
        }
    }

    private void Refresh()
    {
        Apply(SureButton, "Seguro", Confidence == ConfidenceChoice.Sure);
        Apply(UnsureButton, "Dudo", Confidence == ConfidenceChoice.Unsure);
    }

    private static void Apply(Button button, string name, bool marked)
    {
        button.Text = name;
        if (Application.Current?.Resources.TryGetValue(marked ? "PrimaryButton" : "SecondaryButton", out var style) == true)
        {
            button.Style = (Style)style;
        }

        SemanticProperties.SetDescription(button, $"{name}, {(marked ? "marcado" : "no marcado")}");
    }
}
