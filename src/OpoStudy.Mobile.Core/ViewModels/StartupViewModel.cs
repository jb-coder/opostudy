using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Updates;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Splash screen: checks the app version, restores the stored session and routes to home or login.</summary>
public sealed class StartupViewModel(IAuthService auth, INavigationService navigation, IAppUpdateService updates) : ViewModelBase
{
    public override async Task OnAppearingAsync()
    {
        if (await updates.CheckAsync(PageToken) == UpdateRequirement.Required)
        {
            await navigation.GoToAsync(Routes.Root(Routes.UpdateRequired));
            return;
        }

        await auth.RestoreSessionAsync();
        await navigation.GoToAsync(Routes.Root(auth.IsSignedIn ? Routes.Home : Routes.Login));
    }
}
