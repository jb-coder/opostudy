namespace OpoStudy.Mobile.Core.Services;

/// <summary>Version information of the installed app (MAUI <c>AppInfo</c> in the app, replaceable in tests).</summary>
public interface IAppInfoProvider
{
    string Version { get; }

    string Build { get; }
}
