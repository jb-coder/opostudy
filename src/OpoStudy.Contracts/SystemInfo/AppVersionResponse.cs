namespace OpoStudy.Contracts.SystemInfo;

/// <summary>Versions of the mobile app the API supports.</summary>
/// <param name="MinimumVersion">Oldest app version (X.Y.Z) that still works; older ones must update.</param>
/// <param name="LatestVersion">Newest published app version (X.Y.Z).</param>
/// <param name="DownloadUrl">Where to download the app (https).</param>
public sealed record AppVersionResponse(string MinimumVersion, string LatestVersion, Uri DownloadUrl);
