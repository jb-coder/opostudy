using System.Reflection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace OpoStudy.Infrastructure.LegalChanges;

public static class LegalChangesServiceCollectionExtensions
{
    private const int MaxResponseBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Registers the <c>LegalChanges</c> settings (validated when the host starts), the BOE client and the checker.
    /// Only the Worker calls this: the API never reaches the BOE.
    /// </summary>
    public static IServiceCollection AddLegalChanges(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<LegalChangesOptions>, LegalChangesOptionsValidator>());
        services.AddOptions<LegalChangesOptions>()
            .Bind(configuration.GetSection(LegalChangesOptions.SectionName))
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);

        var version = typeof(BoeLegislationClient).Assembly.GetName().Version;
        var userAgent = $"OpoStudy/{version?.Major ?? 0}.{version?.Minor ?? 0}.{version?.Build ?? 0}";
#pragma warning disable EXTEXP0001 // No stable API to opt a single client out of the default resilience handler.
        services.AddHttpClient<IBoeLegislationClient, BoeLegislationClient>(client =>
            {
                client.BaseAddress = BoeLegislationClient.BaseAddress;
                client.Timeout = TimeSpan.FromSeconds(30);
                client.MaxResponseContentBufferSize = MaxResponseBytes;
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            })
            // The service defaults add retries to every client; the checker handles errors itself (a 429 must stop the run, not be retried).
            .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

        services.TryAddScoped<LegalChangeChecker>();
        return services;
    }
}
