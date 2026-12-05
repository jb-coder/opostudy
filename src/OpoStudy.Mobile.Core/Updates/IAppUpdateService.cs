namespace OpoStudy.Mobile.Core.Updates;

/// <summary>Checks at startup whether the installed app is too old and remembers the result for the rest of the session.</summary>
public interface IAppUpdateService
{
    /// <summary>Result of the last <see cref="CheckAsync"/> (<see cref="UpdateRequirement.None"/> before any check).</summary>
    UpdateRequirement Requirement { get; }

    /// <summary>Latest published version from the last successful check.</summary>
    string? LatestVersion { get; }

    /// <summary>Download link from the last successful check.</summary>
    Uri? DownloadUrl { get; }

    /// <summary>Whether Home shows the "new version" notice: an update is recommended and this version was not dismissed.</summary>
    bool ShouldShowUpdateNotice { get; }

    /// <summary>Asks the API with a short timeout. Any failure (offline, timeout, server error) gives <see cref="UpdateRequirement.None"/>; a cancelled <paramref name="cancellationToken"/> propagates.</summary>
    Task<UpdateRequirement> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Hides the notice until a newer latest version is published.</summary>
    void DismissUpdateNotice();
}
