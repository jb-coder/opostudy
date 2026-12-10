using System.ComponentModel;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class FlashcardsPage : ViewModelPage
{
    private readonly ILogger<FlashcardsPage> _logger;
    private bool _hasShownCard;

    public FlashcardsPage(FlashcardsViewModel viewModel, ILogger<FlashcardsPage> logger) : base(viewModel, logger)
    {
        _logger = logger;
        InitializeComponent();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not FlashcardsViewModel viewModel)
        {
            return;
        }

        if (e.PropertyName == nameof(FlashcardsViewModel.IsAnswerShown) && viewModel.IsAnswerShown)
        {
            // Dispatched so the back of the card is already laid out; the view model owns the state, this is only the flip and the focus.
            Dispatcher.Dispatch(async () => await FlipToAnswerSafelyAsync());
        }
        else if (e.PropertyName == nameof(FlashcardsViewModel.ProgressText))
        {
            var isNextCard = _hasShownCard && !string.IsNullOrEmpty(viewModel.ProgressText) && !viewModel.IsAnswerShown;
            if (!string.IsNullOrEmpty(viewModel.ProgressText))
            {
                _hasShownCard = true;
            }

            if (isNextCard)
            {
                // Next card after rating: reset the flip and move the screen reader to its progress label (not on the first load).
                Dispatcher.Dispatch(() =>
                {
                    Card.RotationY = 0;
                    ProgressLabel.SetSemanticFocus();
                });
            }
        }
    }

    /// <summary>Never lets an animation failure crash the app (the dispatched delegate is async void in effect).</summary>
    private async Task FlipToAnswerSafelyAsync()
    {
        try
        {
            await FlipToAnswerAsync();
        }
        catch (Exception ex)
        {
            LogFlipFailed(_logger, ex, ex.GetType().FullName);
            Card.RotationY = 0;
            AnswerHeading.SetSemanticFocus();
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The card flip failed ({ExceptionType})")]
    private static partial void LogFlipFailed(ILogger logger, Exception exception, string? exceptionType);
}