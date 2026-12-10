using System.ComponentModel;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class FlashcardsPage : ViewModelPage
{
    public FlashcardsPage(FlashcardsViewModel viewModel, ILogger<FlashcardsPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FlashcardsViewModel.IsAnswerShown) && sender is FlashcardsViewModel { IsAnswerShown: true })
        {
            // Dispatched so the back of the card is already laid out; the view model owns the state, this is only the flip and the focus.
            Dispatcher.Dispatch(async () => await FlipToAnswerAsync());
        }
    }

    /// <summary>Flips the card (only with animations on) and moves the screen reader to the "Respuesta" heading.</summary>
    private async Task FlipToAnswerAsync()
    {
        if (Motion.AnimationsEnabled && IsLoaded)
        {
            Card.RotationY = -90;
            await Card.RotateYToAsync(0, Motion.FlipMilliseconds, Easing.CubicOut);
        }
        else
        {
            Card.RotationY = 0;
        }

        AnswerHeading.SetSemanticFocus();
    }
}
