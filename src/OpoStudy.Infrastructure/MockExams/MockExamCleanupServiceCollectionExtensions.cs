using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace OpoStudy.Infrastructure.MockExams;

public static class MockExamCleanupServiceCollectionExtensions
{
    /// <summary>Registers the <c>MockExamCleanup</c> settings (validated when the host starts) and the cleaner.</summary>
    public static IServiceCollection AddMockExamCleanup(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<MockExamCleanupOptions>, MockExamCleanupOptionsValidator>());
        services.AddOptions<MockExamCleanupOptions>()
            .Bind(configuration.GetSection(MockExamCleanupOptions.SectionName))
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<AbandonedMockExamCleaner>();
        return services;
    }
}
