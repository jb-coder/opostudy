using System.ComponentModel;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class QuizPage : ViewModelPage
{
    private const string ProgressAnimationName = "QuizProgress";

    public QuizPage(QuizViewModel viewModel, ILogger<QuizPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();

        // Set in code: a XAML binding on BackButtonBehavior.Command does not reach the ViewModel
        // when the page's BindingContext is assigned before InitializeComponent (as ViewModelPage does),
        // so the toolbar back arrow would leave without confirmation. The bar is hidden now, but the behaviour stays as a safety net.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = viewModel.BackCommand });

        QuizProgress.Progress = viewModel.Progress;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(QuizViewModel.Progress) && sender is QuizViewModel viewModel)
        {
            // The progress advances over 200 ms, or jumps when the system has animations off (WCAG 2.3.3).
            if (Motion.AnimationsEnabled && IsLoaded)
            {
                _ = QuizProgress.ProgressTo(viewModel.Progress, Motion.ProgressMilliseconds, Easing.CubicOut);
            }
            else
            {
                QuizProgress.AbortAnimation(ProgressAnimationName);
                QuizProgress.Progress = viewModel.Progress;
            }
        }
    }

    /// <summary>Android back button: same confirmation as the close button.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (BindingContext is QuizViewModel { BackCommand: { } back })
        {
            back.Execute(null);
        }

        return true;
    }
}