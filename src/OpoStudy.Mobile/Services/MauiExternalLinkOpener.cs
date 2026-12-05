using OpoStudy.Mobile.Core.Services;

namespace OpoStudy.Mobile.Services;

/// <summary><see cref="IExternalLinkOpener"/> that opens the link in the system browser.</summary>
internal sealed class MauiExternalLinkOpener : IExternalLinkOpener
{
    public async Task OpenAsync(Uri uri)
    {
        if (!await Browser.Default.OpenAsync(uri, BrowserLaunchMode.External))
        {
            throw new InvalidOperationException("The system could not open the link.");
        }
    }
}
