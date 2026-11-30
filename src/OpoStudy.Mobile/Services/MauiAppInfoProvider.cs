using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Services;

/// <summary><see cref="IAppInfoProvider"/> backed by MAUI <see cref="AppInfo"/>.</summary>
internal sealed class MauiAppInfoProvider : IAppInfoProvider
{
    public string Version => AppInfo.Current.VersionString;

    public string Build => AppInfo.Current.BuildString;
}
