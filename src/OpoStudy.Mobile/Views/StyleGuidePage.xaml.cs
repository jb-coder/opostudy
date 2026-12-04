using System.Reflection;

using OpoStudy.Mobile.Resources;

namespace OpoStudy.Mobile.Views;

public partial class StyleGuidePage : ContentPage
{
    private bool _ringAtEnd;

    public StyleGuidePage()
    {
        IconItems = typeof(Icons)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f is { IsLiteral: true, Name: not nameof(Icons.FontFamily) })
            .Select(f => new IconItem(f.Name, (string)f.GetRawConstantValue()!))
            .ToList();
        BindingContext = this;
        InitializeComponent();
    }

    /// <summary>Every constant of <see cref="Icons"/>, for the icon grid of the catalog.</summary>
    public IReadOnlyList<IconItem> IconItems { get; }

    /// <summary>Debug page only: toggles the animated ring between 10 % and 90 % to check the 200 ms transition.</summary>
    private void OnToggleRingClicked(object? sender, EventArgs e)
    {
        _ringAtEnd = !_ringAtEnd;
        AnimatedRing.Progress = _ringAtEnd ? 0.9 : 0.1;
    }
}

/// <summary>One icon of the catalog: its constant name and glyph.</summary>
public sealed record IconItem(string Name, string Glyph);
