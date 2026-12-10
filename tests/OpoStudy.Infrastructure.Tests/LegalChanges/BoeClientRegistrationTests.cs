using System.Net;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

using OpoStudy.Infrastructure.LegalChanges;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.LegalChanges;

/// <summary>Pins the registration of the BOE client: it must not be wrapped by the retries the service defaults add.</summary>
public sealed class BoeClientRegistrationTests
{
    private sealed class CountingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }

    [Fact]
    public async Task GetMetadataAsync_ServiceUnavailableWithDefaultResilience_IsNotRetried()
    {
        var handler = new CountingHandler();
        var services = new ServiceCollection();
        services.AddLogging();

        // Same defaults as OpoStudy.ServiceDefaults, registered before the client like the Worker does.
        services.ConfigureHttpClientDefaults(b => b.AddStandardResilienceHandler());
        services.AddLegalChanges(new ConfigurationBuilder().Build());
        services.AddHttpClient<IBoeLegislationClient, BoeLegislationClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<IBoeLegislationClient>();
        var ex = await Should.ThrowAsync<BoeApiException>(() => client.GetMetadataAsync("BOE-A-2015-10565", TestContext.Current.CancellationToken));

        ex.IsThrottling.ShouldBeTrue();
        handler.Calls.ShouldBe(1);
    }
}