using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.Options;

using OpoStudy.Contracts.SystemInfo;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class SystemInfoEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Alive_ReturnsOk()
    {
        var response = await _client.GetAsync(new Uri("/alive", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Version_ReturnsAssemblyVersion()
    {
        var version = await _client.GetFromJsonAsync<VersionResponse>(
            new Uri("/api/v1/version", UriKind.Relative), TestContext.Current.CancellationToken);

        version.ShouldNotBeNull();
        version.Version.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task AppVersion_Anonymous_ReturnsDefaultValues()
    {
        var response = await _client.GetFromJsonAsync<AppVersionResponse>(
            new Uri("/api/v1/app-version", UriKind.Relative), TestContext.Current.CancellationToken);

        response.ShouldNotBeNull();
        response.MinimumVersion.ShouldBe("0.0.0");
        response.LatestVersion.ShouldBe("0.0.0");
        response.DownloadUrl.ShouldBe(new Uri("https://github.com/jb-coder/opostudy/releases"));
    }

    [Fact]
    public async Task AppVersion_ConfigurationOverride_ReturnsConfiguredValues()
    {
        await using var custom = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("AppVersion:MinimumVersion", "0.8.0");
            b.UseSetting("AppVersion:LatestVersion", "0.9.1");
            b.UseSetting("AppVersion:DownloadUrl", "https://example.com/download");
        });
        using var client = custom.CreateClient();

        var response = await client.GetFromJsonAsync<AppVersionResponse>(
            new Uri("/api/v1/app-version", UriKind.Relative), TestContext.Current.CancellationToken);

        response.ShouldNotBeNull();
        response.MinimumVersion.ShouldBe("0.8.0");
        response.LatestVersion.ShouldBe("0.9.1");
        response.DownloadUrl.ShouldBe(new Uri("https://example.com/download"));
    }

    [Theory]
    [InlineData("1.0.0", "0.9.0", "https://example.com/d")]
    [InlineData("1.0", "1.0.0", "https://example.com/d")]
    [InlineData("1.0.0-rc.1", "1.0.0", "https://example.com/d")]
    [InlineData("0.0.0", "abc", "https://example.com/d")]
    [InlineData("0.0.0", "", "https://example.com/d")]
    [InlineData("0.0.0", "1.0.0", "http://example.com/d")]
    [InlineData("0.0.0", "1.0.0", "/relative")]
    [InlineData("0.0.0", "1.0.0", "")]
    public void AppVersion_InvalidConfiguration_FailsAtStartup(string minimum, string latest, string url)
    {
        using var custom = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("AppVersion:MinimumVersion", minimum);
            b.UseSetting("AppVersion:LatestVersion", latest);
            b.UseSetting("AppVersion:DownloadUrl", url);
        });

        Should.Throw<OptionsValidationException>(() => custom.CreateClient().Dispose());
    }

    [Fact]
    public async Task UnknownRoute_Authenticated_ReturnsProblemDetails()
    {
        // Authenticated: the fallback policy also applies to unmatched routes, so anonymous callers get 401.
        using var client = factory.CreateClientFor("uid-unknown-route");
        var response = await client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }
}
