using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using OpoStudy.Infrastructure.MockExams;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests;

public sealed class MockExamCleanupOptionsTests
{
    private static IHost BuildHost(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddMockExamCleanup(builder.Configuration);
        return builder.Build();
    }

    [Fact]
    public async Task StartAsync_DefaultValues_StartsHost()
    {
        using var host = BuildHost([]);

        await host.StartAsync(TestContext.Current.CancellationToken);

        var options = host.Services.GetRequiredService<IOptions<MockExamCleanupOptions>>().Value;
        options.Retention.ShouldBe(TimeSpan.FromHours(24));
        options.Interval.ShouldBe(TimeSpan.FromHours(1));
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    [InlineData("1.00:00:01")]
    [InlineData("30.00:00:00")]
    public async Task StartAsync_IntervalOutOfRange_ThrowsOptionsValidationException(string interval)
    {
        using var host = BuildHost(new() { ["MockExamCleanup:Interval"] = interval });

        await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task StartAsync_IntervalOfOneDay_StartsHost()
    {
        using var host = BuildHost(new() { ["MockExamCleanup:Interval"] = "1.00:00:00" });

        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_RetentionBelowSubmissionGrace_ThrowsOptionsValidationException()
    {
        using var host = BuildHost(new() { ["MockExamCleanup:Retention"] = "00:01:00" });

        await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }
}
