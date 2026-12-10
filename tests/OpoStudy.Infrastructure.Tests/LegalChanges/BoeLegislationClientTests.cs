using System.Net;
using System.Reflection;

using OpoStudy.Infrastructure.LegalChanges;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.LegalChanges;

public sealed class BoeLegislationClientTests
{
    private const string NormId = "BOE-A-2015-10565";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Resource(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(name, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static (BoeLegislationClient Client, StubHandler Handler) NewClient(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new StubHandler(status, body);
        return (new BoeLegislationClient(new HttpClient(handler) { BaseAddress = BoeLegislationClient.BaseAddress }), handler);
    }

    [Fact]
    public async Task GetMetadataAsync_WithRealResponse_ReturnsUpdateInstant()
    {
        var (client, handler) = NewClient(Resource("BOE_A_2015_10565_metadatos.json"));

        var updatedAt = await client.GetMetadataAsync(NormId, Ct);

        updatedAt.ShouldBe(new DateTimeOffset(2026, 11, 19, 9, 4, 52, TimeSpan.Zero));
        handler.LastUri!.ToString().ShouldBe("https://www.boe.es/datosabiertos/api/legislacion-consolidada/id/BOE-A-2015-10565/metadatos");
    }

    [Fact]
    public async Task GetIndexAsync_WithRealResponse_ReturnsBlocksWithDates()
    {
        var (client, handler) = NewClient(Resource("BOE_A_2015_10565_texto_indice.json"));

        var blocks = await client.GetIndexAsync(NormId, Ct);

        blocks.Count.ShouldBe(8);
        blocks[0].ShouldBe(("preambulo", new DateOnly(2015, 10, 2)));
        blocks.ShouldContain(b => b.BlockId == "a1");
        handler.LastUri!.ToString().ShouldEndWith("/id/BOE-A-2015-10565/texto/indice");
    }

    [Theory]
    [InlineData("{\"data\":[{\"fecha_actualizacion\":\"2026-11-19\"}]}")]
    [InlineData("{\"data\":[{\"fecha_actualizacion\":20261119}]}")]
    [InlineData("{\"data\":[]}")]
    [InlineData("{}")]
    [InlineData("not json")]
    public async Task GetMetadataAsync_WithUnexpectedFormat_Throws(string body)
    {
        var (client, _) = NewClient(body);

        await Should.ThrowAsync<BoeApiException>(() => client.GetMetadataAsync(NormId, Ct));
    }

    [Theory]
    [InlineData("{\"data\":[{\"bloque\":[{\"id\":\"a1\",\"fecha_actualizacion\":\"2015-10-02\"}]}]}")]
    [InlineData("{\"data\":[{\"bloque\":[{\"id\":\"a1\"}]}]}")]
    [InlineData("{\"data\":[{\"bloque\":[{\"id\":\"\",\"fecha_actualizacion\":\"20151002\"}]}]}")]
    [InlineData("{\"data\":[{}]}")]
    public async Task GetIndexAsync_WithUnexpectedFormat_Throws(string body)
    {
        var (client, _) = NewClient(body);

        await Should.ThrowAsync<BoeApiException>(() => client.GetIndexAsync(NormId, Ct));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    [InlineData(HttpStatusCode.NotFound, false)]
    public async Task GetMetadataAsync_WithErrorStatus_ThrowsWithStatus(HttpStatusCode status, bool throttling)
    {
        var (client, _) = NewClient(string.Empty, status);

        var ex = await Should.ThrowAsync<BoeApiException>(() => client.GetMetadataAsync(NormId, Ct));

        ex.StatusCode.ShouldBe(status);
        ex.IsThrottling.ShouldBe(throttling);
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("BOE-A-2015-1/../x")]
    [InlineData("BOE-B-2015-1")]
    public async Task GetMetadataAsync_WithMalformedNormId_ThrowsWithoutRequest(string normId)
    {
        var (client, handler) = NewClient(string.Empty);

        await Should.ThrowAsync<ArgumentException>(() => client.GetMetadataAsync(normId, Ct));

        handler.LastUri.ShouldBeNull();
    }
}
