using NSubstitute;

using OpoStudy.Mobile.Core.Diagnostics;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Diagnostics;

public sealed class CrashReportingServiceTests
{
    private readonly ICrashReporter _reporter = Substitute.For<ICrashReporter>();
    private readonly ICrashReportSettings _settings = Substitute.For<ICrashReportSettings>();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Initialize_AppliesSavedPreference(bool enabled)
    {
        _settings.Enabled.Returns(enabled);

        new CrashReportingService(_reporter, _settings).Initialize();

        _reporter.Received(1).SetCollectionEnabled(enabled);
    }

    [Fact]
    public void SetEnabled_Disabling_SavesAndApplies()
    {
        var sut = new CrashReportingService(_reporter, _settings);

        sut.SetEnabled(false);

        _settings.Enabled.ShouldBeFalse();
        _reporter.Received(1).SetCollectionEnabled(false);
    }

    [Fact]
    public void Enabled_ReflectsSettings()
    {
        _settings.Enabled.Returns(false);

        new CrashReportingService(_reporter, _settings).Enabled.ShouldBeFalse();
    }
}
