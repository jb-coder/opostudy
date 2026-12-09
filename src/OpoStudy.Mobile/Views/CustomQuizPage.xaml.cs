using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class CustomQuizPage : ViewModelPage
{
    public CustomQuizPage(CustomQuizViewModel viewModel, ILogger<CustomQuizPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
