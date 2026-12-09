using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Updates;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>Blocking screen shown when the installed app is older than the minimum supported version.</summary>
public sealed partial class UpdateRequiredViewModel(
    IAppUpdateService updates,
    IAppInfoProvider appInfo,
    IExternalLinkOpener linkOpener,
    IScreenReaderAnnouncer announcer,
    ILogger<UpdateRequiredViewModel> logger) : ViewModelBase(announcer)
{
    public string Message =>
        $"Esta versión de OpoStudy ({appInfo.Version}) ya no es compatible. Descarga la versión {updates.LatestVersion} para seguir estudiando.";

    [RelayCommand]
    private async Task DownloadAsync()
    {
        ErrorMessage = null;
        if (updates.DownloadUrl is not { } url)
        {
            ErrorMessage = OpenFailedMessage;
            return;
        }

        try
        {
            await linkOpener.OpenAsync(url);
        }
        catch (Exception ex)
        {
            LogOpenFailed(ex, ex.GetType().FullName);
            ErrorMessage = OpenFailedMessage;
        }
    }

    private const string OpenFailedMessage = "No se ha podido abrir el enlace de descarga.";

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open the download link ({ExceptionType})")]
    private partial void LogOpenFailed(Exception exception, string? exceptionType);
}
