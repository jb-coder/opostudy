using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class UpdateRequiredPage : ViewModelPage
{
    public UpdateRequiredPage(UpdateRequiredViewModel viewModel, ILogger<UpdateRequiredPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
