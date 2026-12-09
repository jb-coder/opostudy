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
#if CRASH_TEST
        AddCrashTestButton();
#endif
    }

#if CRASH_TEST
    /// <summary>Local crash test only (-p:CrashTest=true): throws from a click handler, so it is an unhandled .NET exception.</summary>
    private void AddCrashTestButton()
    {
        var button = new Button { Text = "Forzar fallo" };
        button.SetDynamicResource(StyleProperty, "SecondaryButton");
        button.Clicked += (_, _) => throw new InvalidOperationException("Crash test");
        ContentStack.Children.Add(button);

        // Goes through the same path as a handled unexpected error: ApiErrorMessages raises UnexpectedErrorObserved.
        var nonFatal = new Button { Text = "Forzar error no fatal" };
        nonFatal.SetDynamicResource(StyleProperty, "SecondaryButton");
        nonFatal.Clicked += (_, _) =>
            ((SettingsViewModel)BindingContext).ErrorMessage = OpoStudy.Mobile.Core.Api.ApiErrorMessages.From(new InvalidOperationException("Non-fatal crash test"));
        ContentStack.Children.Add(nonFatal);
    }
#endif
}