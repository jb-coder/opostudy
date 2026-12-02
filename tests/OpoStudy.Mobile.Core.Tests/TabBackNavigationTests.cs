using OpoStudy.Mobile.Core.Navigation;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public class TabBackNavigationTests
{
    [Fact]
    public void ShouldGoHome_HomeRoot_ReturnsFalse() =>
        TabBackNavigation.ShouldGoHome(Routes.Home, 1).ShouldBeFalse();

    [Fact]
    public void ShouldGoHome_StatsRoot_ReturnsTrue() =>
        TabBackNavigation.ShouldGoHome(Routes.Stats, 1).ShouldBeTrue();

    [Fact]
    public void ShouldGoHome_SettingsRoot_ReturnsTrue() =>
        TabBackNavigation.ShouldGoHome(Routes.Settings, 1).ShouldBeTrue();

    [Fact]
    public void ShouldGoHome_StatsWithPushedPage_ReturnsFalse() =>
        TabBackNavigation.ShouldGoHome(Routes.Stats, 2).ShouldBeFalse();

    [Theory]
    [InlineData("quiz")]
    [InlineData("")]
    [InlineData(null)]
    public void ShouldGoHome_UnknownRoute_ReturnsFalse(string? route) =>
        TabBackNavigation.ShouldGoHome(route, 1).ShouldBeFalse();
}