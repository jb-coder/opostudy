using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using OpoStudy.Infrastructure.LegalChanges;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests.LegalChanges;

public sealed class LegalChangesOptionsTests
{
    private static IHost BuildHost(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddLegalChanges(builder.Configuration);
        return builder.Build();
    }

    [Fact]
    public async Task StartAsync_DefaultValues_StartsHostAndRegistersClient()
    {
        using var host = BuildHost([]);

        await host.StartAsync(TestContext.Current.CancellationToken);

        var options = host.Services.GetRequiredService<IOptions<LegalChangesOptions>>().Value;
        options.Enabled.ShouldBeTrue();
        options.Interval.ShouldBe(TimeSpan.FromHours(24));
        options.MinRecheckAge.ShouldBe(TimeSpan.FromHours(20));
        options.MaxRequestsPerRun.ShouldBe(100);
        options.RequestDelay.ShouldBe(TimeSpan.FromSeconds(1));
        host.Services.GetRequiredService<IBoeLegislationClient>().ShouldBeOfType<BoeLegislationClient>();
    }

    [Theory]
    [InlineData("Interval", "00:00:00")]
    [InlineData("Interval", "-01:00:00")]
    [InlineData("Interval", "1.00:00:01")]
    [InlineData("MaxRequestsPerRun", "0")]
    [InlineData("MaxRequestsPerRun", "501")]
    [InlineData("RequestDelay", "00:00:00.500")]
    [InlineData("MinRecheckAge", "-01:00:00")]
    public async Task StartAsync_InvalidValue_FailsValidation(string key, string value)
    {
        using var host = BuildHost(new() { [$"LegalChanges:{key}"] = value });

        await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }
}
