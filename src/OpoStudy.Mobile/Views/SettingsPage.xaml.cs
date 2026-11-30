using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class SettingsPage : ViewModelPage
{
    public SettingsPage(SettingsViewModel viewModel, ILogger<SettingsPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
#if DEBUG
        DevelopmentSection.IsVisible = true;
#endif
    }
}