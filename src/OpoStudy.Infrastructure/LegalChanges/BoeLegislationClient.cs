using System.Globalization;
using System.Text.Json;

using OpoStudy.Domain.Questions;

namespace OpoStudy.Infrastructure.LegalChanges;

/// <summary>Typed <see cref="HttpClient"/> over <c>https://www.boe.es/datosabiertos/api/legislacion-consolidada/</c>.</summary>
public sealed class BoeLegislationClient(HttpClient http) : IBoeLegislationClient
{
    public static readonly Uri BaseAddress = new("https://www.boe.es/datosabiertos/api/legislacion-consolidada/");

    private const string MetadataDateFormat = "yyyyMMdd'T'HHmmss'Z'";
    private const string BlockDateFormat = "yyyyMMdd";

    public async Task<DateTimeOffset> GetMetadataAsync(string normId, CancellationToken cancellationToken)
    {
        using var document = await GetJsonAsync(normId, "metadatos", cancellationToken);
        var date = FirstData(document).GetStringProperty("fecha_actualizacion");
        if (!DateTimeOffset.TryParseExact(
                date, MetadataDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var updatedAt))
        {
            throw new BoeApiException($"Unexpected fecha_actualizacion format '{date}' in the metadata of {normId}.");
        }

        return updatedAt;
    }

    public async Task<IReadOnlyList<(string BlockId, DateOnly UpdatedOn)>> GetIndexAsync(string normId, CancellationToken cancellationToken)
    {
        using var document = await GetJsonAsync(normId, "texto/indice", cancellationToken);
        var blocksElement = FirstData(document);
        if (!blocksElement.TryGetProperty("bloque", out var array) || array.ValueKind != JsonValueKind.Array)
        {
            throw new BoeApiException($"The index of {normId} has no 'bloque' array.");
        }

        var blocks = new List<(string, DateOnly)>();
        foreach (var block in array.EnumerateArray())
        {
            var id = block.GetStringProperty("id");
            var date = block.GetStringProperty("fecha_actualizacion");
            if (id.Length == 0 || !DateOnly.TryParseExact(date, BlockDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var updatedOn))
            {
                throw new BoeApiException($"Unexpected block '{id}' / date '{date}' in the index of {normId}.");
            }

            blocks.Add((id, updatedOn));
        }

        return blocks;
    }

    private static JsonElement FirstData(JsonDocument document)
    {
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("data", out var data)
            && data.ValueKind == JsonValueKind.Array
            && data.GetArrayLength() > 0
            && data[0].ValueKind == JsonValueKind.Object)
        {
            return data[0];
        }

        throw new BoeApiException("The response has no data[0] object.");
    }

    private async Task<JsonDocument> GetJsonAsync(string normId, string resource, CancellationToken cancellationToken)
    {
        // The id ends up in the URL: only well-formed BOE ids are accepted.
        if (!SourceUrlPolicy.IsBoeNormId(normId))
        {
            throw new ArgumentException($"'{normId}' is not a BOE norm id.", nameof(normId));
        }

        try
        {
            using var response = await http.GetAsync(new Uri($"id/{normId}/{resource}", UriKind.Relative), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BoeApiException($"BOE answered {(int)response.StatusCode} for {normId}/{resource}.", response.StatusCode);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new BoeApiException($"The request for {normId}/{resource} failed.", ex.StatusCode, ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BoeApiException($"The request for {normId}/{resource} timed out.", ex);
        }
        catch (JsonException ex)
        {
            throw new BoeApiException($"The response for {normId}/{resource} is not valid JSON.", ex);
        }
    }
}

internal static class BoeJsonExtensions
{
    public static string GetStringProperty(this JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }

        throw new BoeApiException($"Missing or non-string property '{name}'.");
    }
}
