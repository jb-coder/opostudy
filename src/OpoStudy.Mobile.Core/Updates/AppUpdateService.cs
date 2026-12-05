using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Reminders;
using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Core.Updates;

/// <summary><see cref="IAppUpdateService"/> over the API and <see cref="IPreferencesStore"/>.</summary>
public sealed partial class AppUpdateService(
    IOpoStudyApi api,
    IAppInfoProvider appInfo,
    IPreferencesStore preferences,
    ILogger<AppUpdateService> logger,
    TimeSpan? timeout = null) : IAppUpdateService
{
    internal const string DismissedVersionKey = "update.dismissedVersion";

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(3);

    public UpdateRequirement Requirement { get; private set; }

    public string? LatestVersion { get; private set; }

    public Uri? DownloadUrl { get; private set; }

    public bool ShouldShowUpdateNotice =>
        Requirement == UpdateRequirement.Recommended
        && LatestVersion is { } latest
        && !string.Equals(preferences.GetString(DismissedVersionKey), latest, StringComparison.Ordinal);

    public async Task<UpdateRequirement> CheckAsync(CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout ?? DefaultTimeout);
        try
        {
            var response = await api.GetAppVersionAsync(limit.Token);
            Requirement = AppVersionPolicy.Evaluate(appInfo.Version, response.MinimumVersion, response.LatestVersion);
            LatestVersion = response.LatestVersion;
            DownloadUrl = response.DownloadUrl;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Offline, timeout, 5xx or invalid JSON: never block the app because of the check.
            LogCheckFailed(ex, ex.GetType().FullName);
            Requirement = UpdateRequirement.None;
        }

        return Requirement;
    }

    public void DismissUpdateNotice()
    {
        if (LatestVersion is { } latest)
        {
            preferences.SetString(DismissedVersionKey, latest);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check the app version ({ExceptionType})")]
    private partial void LogCheckFailed(Exception exception, string? exceptionType);
}
