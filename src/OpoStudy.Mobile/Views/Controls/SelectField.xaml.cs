using System.ComponentModel;

using OpoStudy.Mobile.Resources;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Frame for a native selector (<c>Picker</c>, <c>DatePicker</c> or <c>TimePicker</c>, set as the content) with a dropdown icon on the right.
/// The icon is decorative and input transparent: the touch reaches the control, so the whole field is the touch target, and the accessible
/// name stays on the native control (its <c>SemanticProperties.Description</c>). A disabled control dims the whole field.
/// </summary>
public partial class SelectField : ContentView
{
    public static readonly BindableProperty IconProperty =
        BindableProperty.Create(nameof(Icon), typeof(string), typeof(SelectField), Icons.ExpandMore);

    private View? _inner;
    private View? _host;
    private View? _frame;
    private Label? _icon;

    public SelectField()
    {
        InitializeComponent();
    }

    /// <summary>Codepoint of the <c>Icons</c> font: <c>ExpandMore</c> (default) for a list, <c>Calendar</c> for a date, <c>Clock</c> for a time.</summary>
    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_icon is not null)
        {
            _icon.SizeChanged -= OnIconSizeChanged;
        }

        _frame = GetTemplateChild("Frame") as View;
        _host = GetTemplateChild("ContentHost") as View;
        _icon = GetTemplateChild("IconLabel") as Label;
        if (_icon is not null)
        {
            _icon.SizeChanged += OnIconSizeChanged;
        }

        UpdateContentMargin();
        UpdateDimming();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(Content))
        {
            if (_inner is not null)
            {
                _inner.PropertyChanged -= OnInnerPropertyChanged;
            }

            _inner = Content;
            if (_inner is not null)
            {
                _inner.PropertyChanged += OnInnerPropertyChanged;
            }

            UpdateDimming();
        }
    }

    private void OnInnerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IsEnabled))
        {
            UpdateDimming();
        }
    }

    // Only the templated frame is dimmed, so an Opacity set on the SelectField by its user is left alone.
    private void UpdateDimming()
    {
        if (_frame is not null)
        {
            _frame.Opacity = _inner is { IsEnabled: false } ? (double)Application.Current!.Resources["DimmedOpacity"] : 1;
        }
    }

    // A tap outside the native control (icon or padding) opens it as a tap on the control would.
    private void OnFieldTapped(object? sender, TappedEventArgs e)
    {
        switch (_inner)
        {
            case { IsEnabled: false }:
                return;
            case Picker picker:
                picker.IsOpen = true;
                break;
            case DatePicker datePicker:
                datePicker.IsOpen = true;
                break;
            case TimePicker timePicker:
                timePicker.IsOpen = true;
                break;
        }
    }

    private void OnIconSizeChanged(object? sender, EventArgs e) => UpdateContentMargin();

    // The text stops where the icon starts: the icon grows with the font scale, so the margin follows its measured width.
    private void UpdateContentMargin()
    {
        if (_host is not null && _icon is { Width: > 0 })
        {
            _host.Margin = new Thickness(0, 0, _icon.Width + (double)Application.Current!.Resources["SpaceS"], 0);
        }
    }
}
