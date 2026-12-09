using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class QuizHistoryPage : ViewModelPage
{
    public QuizHistoryPage(QuizHistoryViewModel viewModel, ILogger<QuizHistoryPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
