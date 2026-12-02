using System.ComponentModel;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class MockExamPage : ViewModelPage
{
    private const string ProgressAnimationName = "AnsweredBar";

    public MockExamPage(MockExamViewModel viewModel, ILogger<MockExamPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();

        // Set in code for the same reason as in QuizPage: the BindingContext is assigned before InitializeComponent.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = viewModel.ExitCommand });

        AnsweredBar.Progress = viewModel.AnsweredProgress;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MockExamViewModel.AnsweredProgress) && sender is MockExamViewModel viewModel)
        {
            // The progress advances over 200 ms, or jumps when the system has animations off (WCAG 2.3.3).
            // The animation is our own (named), not ProgressTo's, so that it can be cancelled by name.
            AnsweredBar.AbortAnimation(ProgressAnimationName);
            if (Motion.AnimationsEnabled && IsLoaded)
            {
                AnsweredBar.Animate(
                    ProgressAnimationName,
                    value => AnsweredBar.Progress = value,
                    AnsweredBar.Progress,
                    viewModel.AnsweredProgress,
                    length: Motion.ProgressMilliseconds,
                    easing: Easing.CubicOut);
            }
            else
            {
                AnsweredBar.Progress = viewModel.AnsweredProgress;
            }
        }
    }

    /// <summary>Android back button: same confirmation as the close button.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (BindingContext is MockExamViewModel { ExitCommand: { } exit })
        {
            exit.Execute(null);
        }

        return true;
    }
}