using System.Reflection;

using Microsoft.Extensions.Options;

using OpoStudy.Contracts.SystemInfo;

namespace OpoStudy.Api.Features.SystemInfo;

internal static class SystemInfoEndpoints
{
    public static RouteGroupBuilder MapSystemInfoEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/version", GetVersion)
            .WithName("GetVersion")
            .WithTags("SystemInfo")
            .WithSummary("Deployed API version")
            .AllowAnonymous();

        api.MapGet("/app-version", GetAppVersion)
            .WithName("GetAppVersion")
            .WithTags("SystemInfo")
            .WithSummary("Minimum and latest supported app versions")
            .AllowAnonymous();

        return api;
    }

    private static AppVersionResponse GetAppVersion(IOptionsMonitor<AppVersionOptions> options)
    {
        var current = options.CurrentValue;
        return new AppVersionResponse(current.MinimumVersion, current.LatestVersion, new Uri(current.DownloadUrl));
    }

    private static VersionResponse GetVersion()
    {
        var version = typeof(SystemInfoEndpoints).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";

        return new VersionResponse(version);
    }
}