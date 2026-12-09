using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class ExamDatePage : ViewModelPage
{
    public ExamDatePage(ExamDateViewModel viewModel, ILogger<ExamDatePage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
