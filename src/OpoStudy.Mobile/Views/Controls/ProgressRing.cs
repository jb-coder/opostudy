using Microsoft.Maui.Graphics;

using OpoStudy.Mobile.Core.Controls;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Circular progress indicator with the percentage as text in the centre. The ring is decorative: the value is always in the text and in
/// <see cref="SemanticProperties.DescriptionProperty"/>. The value change animates over 200 ms only when <see cref="Motion.AnimationsEnabled"/>.
/// </summary>
public sealed class ProgressRing : ContentView
{
    private const string AnimationName = "ProgressRingValue";

    public static readonly BindableProperty ProgressProperty =
        BindableProperty.Create(nameof(Progress), typeof(double), typeof(ProgressRing), 0d, propertyChanged: (b, o, n) => ((ProgressRing)b).OnProgressChanged((double)o, (double)n));

    public static readonly BindableProperty TrackColorProperty =
        BindableProperty.Create(nameof(TrackColor), typeof(Color), typeof(ProgressRing), Colors.Transparent, propertyChanged: (b, _, _) => ((ProgressRing)b).Redraw());

    public static readonly BindableProperty ProgressColorProperty =
        BindableProperty.Create(nameof(ProgressColor), typeof(Color), typeof(ProgressRing), Colors.Transparent, propertyChanged: (b, _, _) => ((ProgressRing)b).Redraw());

    public static readonly BindableProperty ThicknessProperty =
        BindableProperty.Create(nameof(Thickness), typeof(double), typeof(ProgressRing), 10d, propertyChanged: (b, _, _) => ((ProgressRing)b).Redraw());

    /// <summary>Optional name of what the ring measures, e.g. "Objetivo diario"; it prefixes the description for the reader.</summary>
    public static readonly BindableProperty LabelProperty =
        BindableProperty.Create(nameof(Label), typeof(string), typeof(ProgressRing), string.Empty, propertyChanged: (b, _, _) => ((ProgressRing)b).UpdateText());

    private readonly RingDrawable _drawable = new();
    private readonly GraphicsView _graphics;
    private readonly Label _percentage;

    public ProgressRing()
    {
        // The percentage grows with the system font size, so the ring grows with it (up to 2x) to keep the text inside.
        var size = ResourceDouble("ProgressRingSize", 96) * Math.Clamp(SystemFontScale(), 1, 2);
        WidthRequest = size;
        HeightRequest = size;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        Thickness = ResourceDouble("ProgressRingThickness", 10);

        _graphics = new GraphicsView { Drawable = _drawable };
        AutomationProperties.SetIsInAccessibleTree(_graphics, false);

        _percentage = new Label
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            FontFamily = "AppBold",
            LineBreakMode = LineBreakMode.NoWrap,
        };
        AutomationProperties.SetIsInAccessibleTree(_percentage, false);
        _percentage.SetDynamicResource(Microsoft.Maui.Controls.Label.FontSizeProperty, "FontSizeBody");

        Content = new Grid { Children = { _graphics, _percentage } };

        // Defaults follow the theme: track = Surface (decorative, on PrimaryContainer), progress = Primary.
        this.SetAppThemeColor(TrackColorProperty, ResourceColor("SurfaceLight"), ResourceColor("SurfaceDark"));
        this.SetAppThemeColor(ProgressColorProperty, ResourceColor("PrimaryLight"), ResourceColor("PrimaryDark"));
        _percentage.SetAppThemeColor(Microsoft.Maui.Controls.Label.TextColorProperty, ResourceColor("OnPrimaryContainerLight"), ResourceColor("OnPrimaryContainerDark"));

        _drawable.Value = ProgressRingText.Clamp(Progress);
        UpdateText();
    }

    /// <summary>Progress between 0 and 1 (values outside are clamped).</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Color TrackColor
    {
        get => (Color)GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    public Color ProgressColor
    {
        get => (Color)GetValue(ProgressColorProperty);
        set => SetValue(ProgressColorProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        Redraw();
    }

    private static double SystemFontScale()
    {
#if ANDROID
        return Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1;
#else
        return 1;
#endif
    }

    private static double ResourceDouble(string key, double fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is double d ? d : fallback;

    private static Color ResourceColor(string key) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c ? c : Colors.Transparent;

    private void OnProgressChanged(double oldValue, double newValue)
    {
        UpdateText();

        this.AbortAnimation(AnimationName);

        // Start from what is currently drawn (an animation may have been mid-way), not from the previous target.
        var from = _drawable.Value;
        var to = ProgressRingText.Clamp(newValue);

        if (!Motion.AnimationsEnabled || !IsLoaded || from == to)
        {
            _drawable.Value = to;
            Redraw();
            return;
        }

        new Animation(
            v =>
            {
                _drawable.Value = v;
                Redraw();
            },
            from,
            to).Commit(this, AnimationName, length: Motion.ProgressMilliseconds, easing: Easing.CubicOut);
    }

    private void UpdateText()
    {
        _percentage.Text = ProgressRingText.Percentage(Progress);
        SemanticProperties.SetDescription(this, ProgressRingText.Description(Progress, Label));
    }

    private void Redraw()
    {
        _drawable.TrackColor = TrackColor;
        _drawable.ProgressColor = ProgressColor;
        _drawable.Thickness = (float)Thickness;
        _graphics.Invalidate();
    }

    private sealed class RingDrawable : IDrawable
    {
        public double Value { get; set; }

        public Color TrackColor { get; set; } = Colors.Transparent;

        public Color ProgressColor { get; set; } = Colors.Transparent;

        public float Thickness { get; set; } = 10;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var side = Math.Min(dirtyRect.Width, dirtyRect.Height) - Thickness;
            if (side <= 0)
            {
                return;
            }

            var x = dirtyRect.X + ((dirtyRect.Width - side) / 2f);
            var y = dirtyRect.Y + ((dirtyRect.Height - side) / 2f);

            canvas.StrokeSize = Thickness;
            canvas.StrokeLineCap = LineCap.Round;

            canvas.StrokeColor = TrackColor;
            canvas.DrawEllipse(x, y, side, side);

            if (Value <= 0)
            {
                return;
            }

            canvas.StrokeColor = ProgressColor;
            if (Value >= 1)
            {
                canvas.DrawEllipse(x, y, side, side);
                return;
            }

            // Angles in Microsoft.Maui.Graphics: 0 is 3 o'clock and positive is counter-clockwise. Start at 12 o'clock, go clockwise.
            canvas.DrawArc(x, y, side, side, 90, (float)(90 - (360 * Value)), true, false);
        }
    }
}