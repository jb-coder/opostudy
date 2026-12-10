using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace OpoStudy.Infrastructure.Tests.LegalChanges;

/// <summary>Stands in for the BOE open data API: answers from memory and records every request.</summary>
internal sealed class FakeBoeHandler : HttpMessageHandler
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _responses = new(StringComparer.Ordinal);

    /// <summary>Paths requested so far, as <c>BOE-A-…/metadatos</c> or <c>BOE-A-…/texto/indice</c>.</summary>
    public List<string> Requests { get; } = [];

    public int MetadataRequests(string normId) => Requests.Count(r => r == $"{normId}/metadatos");

    public int IndexRequests(string normId) => Requests.Count(r => r == $"{normId}/texto/indice");

    public FakeBoeHandler SetNorm(string normId, DateTimeOffset updatedAt, params (string BlockId, DateOnly UpdatedOn)[] blocks)
    {
        var metadata = new
        {
            status = new { code = "200", text = "ok" },
            data = new[] { new { fecha_actualizacion = updatedAt.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture), identificador = normId } },
        };
        var index = new
        {
            status = new { code = "200", text = "ok" },
            data = new[]
            {
                new
                {
                    bloque = blocks.Select(b => new { id = b.BlockId, fecha_actualizacion = b.UpdatedOn.ToString("yyyyMMdd", CultureInfo.InvariantCulture) }).ToArray(),
                },
            },
        };
        _responses[$"{normId}/metadatos"] = (HttpStatusCode.OK, JsonSerializer.Serialize(metadata));
        _responses[$"{normId}/texto/indice"] = (HttpStatusCode.OK, JsonSerializer.Serialize(index));
        return this;
    }

    public FakeBoeHandler SetStatus(string normId, HttpStatusCode status)
    {
        _responses[$"{normId}/metadatos"] = (status, string.Empty);
        _responses[$"{normId}/texto/indice"] = (status, string.Empty);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        const string Marker = "/id/";
        var path = request.RequestUri!.AbsolutePath;
        var key = path[(path.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length)..];
        Requests.Add(key);
        var (status, body) = _responses.TryGetValue(key, out var found) ? found : (HttpStatusCode.NotFound, string.Empty);
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }
}
