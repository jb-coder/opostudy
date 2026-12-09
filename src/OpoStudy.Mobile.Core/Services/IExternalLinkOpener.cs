namespace OpoStudy.Mobile.Core.Services;

/// <summary>Opens a link in the system browser (MAUI <c>Browser</c> in the app, replaceable in tests).</summary>
public interface IExternalLinkOpener
{
    Task OpenAsync(Uri uri);
}
