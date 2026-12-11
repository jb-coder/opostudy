using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class ReviewSheetPage : ViewModelPage
{
    public ReviewSheetPage(ReviewSheetViewModel viewModel, ILogger<ReviewSheetPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
