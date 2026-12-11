using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Mobile.Services;

namespace OpoStudy.Mobile;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_services.GetRequiredService<AppShell>());
        _services.GetRequiredService<MauiAppLifecycle>().Attach(window);
        return window;
    }
}