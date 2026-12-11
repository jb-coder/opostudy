using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class QuestionSearchPage : ViewModelPage
{
    public QuestionSearchPage(QuestionSearchViewModel viewModel, ILogger<QuestionSearchPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
