using Microsoft.Extensions.Time.Testing;

using OpoStudy.Mobile.Core.Navigation;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Widgets;

public sealed class LaunchActionQueueTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void TryTake_Requested_ReturnsTheActionOnlyOnce()
    {
        var sut = new LaunchActionQueue(_time);
        sut.Request(LaunchAction.DailySession);

        sut.TryTake(out var first).ShouldBeTrue();
        first.ShouldBe(LaunchAction.DailySession);
        sut.TryTake(out _).ShouldBeFalse();
    }

    [Fact]
    public void TryTake_NothingRequested_ReturnsFalse()
    {
        new LaunchActionQueue(_time).TryTake(out _).ShouldBeFalse();
    }

    [Fact]
    public void TryTake_OlderThan30Seconds_DropsTheAction()
    {
        var sut = new LaunchActionQueue(_time);
        sut.Request(LaunchAction.DailySession);
        _time.Advance(TimeSpan.FromSeconds(31));

        sut.TryTake(out _).ShouldBeFalse();
    }

    [Fact]
    public void TryTake_Within30Seconds_ReturnsTheAction()
    {
        var sut = new LaunchActionQueue(_time);
        sut.Request(LaunchAction.DailySession);
        _time.Advance(TimeSpan.FromSeconds(30));

        sut.TryTake(out _).ShouldBeTrue();
    }
}
