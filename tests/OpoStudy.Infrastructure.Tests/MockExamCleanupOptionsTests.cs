using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using OpoStudy.Infrastructure.MockExams;

using Shouldly;

namespace OpoStudy.Infrastructure.Tests;

public sealed class MockExamCleanupOptionsTests
{
    private static MockExamCleanupOptions Resolve(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        using var provider = new ServiceCollection().AddMockExamCleanup(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<MockExamCleanupOptions>>().Value;
    }

    [Fact]
    public void Validate_DefaultValues_AreAccepted()
    {
        var options = Resolve([]);

        options.Retention.ShouldBe(TimeSpan.FromHours(24));
        options.Interval.ShouldBe(TimeSpan.FromHours(1));
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    public void Validate_NonPositiveInterval_IsRejected(string interval)
    {
        Should.Throw<OptionsValidationException>(() => Resolve(new() { ["MockExamCleanup:Interval"] = interval }));
    }

    [Fact]
    public void Validate_RetentionBelowSubmissionGrace_IsRejected()
    {
        Should.Throw<OptionsValidationException>(() => Resolve(new() { ["MockExamCleanup:Retention"] = "00:01:00" }));
    }
}
