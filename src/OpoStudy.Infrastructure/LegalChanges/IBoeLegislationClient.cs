namespace OpoStudy.Infrastructure.LegalChanges;

/// <summary>Read-only client of the BOE open data API of consolidated legislation.</summary>
public interface IBoeLegislationClient
{
    /// <summary>Returns the <c>fecha_actualizacion</c> (UTC) of the norm metadata.</summary>
    /// <exception cref="BoeApiException">The request failed or the response has an unexpected shape.</exception>
    Task<DateTimeOffset> GetMetadataAsync(string normId, CancellationToken cancellationToken);

    /// <summary>Returns the id and last modification date of every block of the norm text.</summary>
    /// <exception cref="BoeApiException">The request failed or the response has an unexpected shape.</exception>
    Task<IReadOnlyList<(string BlockId, DateOnly UpdatedOn)>> GetIndexAsync(string normId, CancellationToken cancellationToken);
}
