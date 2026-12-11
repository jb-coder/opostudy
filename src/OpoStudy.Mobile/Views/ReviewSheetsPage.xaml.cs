using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class ReviewSheetsPage : ViewModelPage
{
    public ReviewSheetsPage(ReviewSheetsViewModel viewModel, ILogger<ReviewSheetsPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
