using OpoStudy.Mobile.Core.Diagnostics;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Diagnostics;

public sealed class PreferencesCrashReportSettingsTests
{
    private readonly FakePreferencesStore _preferences = new();

    [Fact]
    public void Enabled_NothingSaved_ReturnsTrue() =>
        new PreferencesCrashReportSettings(_preferences).Enabled.ShouldBeTrue();

    [Fact]
    public void Enabled_SetToFalse_PersistsIt()
    {
        var sut = new PreferencesCrashReportSettings(_preferences);

        sut.Enabled = false;

        sut.Enabled.ShouldBeFalse();
        new PreferencesCrashReportSettings(_preferences).Enabled.ShouldBeFalse();
    }

    [Fact]
    public void Enabled_CorruptValue_ReturnsTrue()
    {
        _preferences.Values[PreferencesCrashReportSettings.EnabledKey] = "not-a-bool";

        new PreferencesCrashReportSettings(_preferences).Enabled.ShouldBeTrue();
    }
}
