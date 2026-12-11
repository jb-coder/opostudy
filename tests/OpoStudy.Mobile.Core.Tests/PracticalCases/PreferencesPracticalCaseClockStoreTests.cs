using NSubstitute;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.PracticalCases;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

public sealed class PreferencesPracticalCaseClockStoreTests
{
    private static readonly Guid Id = Guid.Parse("cccccccc-0000-0000-0000-000000000001");

    private readonly FakePreferencesStore _preferences = new();

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private PreferencesPracticalCaseClockStore CreateSut(string? uid = "uid-1")
    {
        _auth.UserId.Returns(uid);
        return new PreferencesPracticalCaseClockStore(_preferences, _auth);
    }

    private static PracticalCaseClock Clock() => new(1234, true, new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Find_AfterSave_ReturnsTheClock()
    {
        var sut = CreateSut();

        sut.Save(Id, Clock());

        sut.Find(Id).ShouldBe(Clock());
    }

    [Fact]
    public void Find_OtherUser_ReturnsNullAndKeysCarryTheUid()
    {
        CreateSut("uid-1").Save(Id, Clock());

        CreateSut("uid-2").Find(Id).ShouldBeNull();
        _preferences.Values.Keys.ShouldAllBe(k => k.Contains("uid-1", StringComparison.Ordinal));
        _preferences.Values.Keys.ShouldContain($"practical-case-clock:uid-1:{Id}");
    }

    [Fact]
    public void Save_WithoutSession_StoresNothing()
    {
        var sut = CreateSut(uid: null);

        sut.Save(Id, Clock());
        sut.SetCountdownDefault(true);

        _preferences.Values.ShouldBeEmpty();
        sut.Find(Id).ShouldBeNull();
        sut.GetCountdownDefault().ShouldBeFalse();
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"ElapsedSeconds\":-5,\"CountdownEnabled\":true,\"SavedAt\":\"2026-12-01T10:00:00+00:00\"}")]
    public void Find_CorruptValue_ReturnsNullAndRemovesTheKey(string json)
    {
        var sut = CreateSut();
        var key = $"practical-case-clock:uid-1:{Id}";
        _preferences.SetString(key, json);

        sut.Find(Id).ShouldBeNull();

        _preferences.GetString(key).ShouldBeNull();
    }

    [Fact]
    public void Delete_RemovesTheClock()
    {
        var sut = CreateSut();
        sut.Save(Id, Clock());

        sut.Delete(Id);

        sut.Find(Id).ShouldBeNull();
    }

    [Fact]
    public void GetCountdownDefault_Initially_IsFalse() => CreateSut().GetCountdownDefault().ShouldBeFalse();

    [Fact]
    public void GetCountdownDefault_AfterSetting_ReturnsTheLastChoicePerUser()
    {
        CreateSut("uid-1").SetCountdownDefault(true);

        CreateSut("uid-1").GetCountdownDefault().ShouldBeTrue();
        CreateSut("uid-2").GetCountdownDefault().ShouldBeFalse();
        _preferences.Values.Keys.ShouldContain("practical-case-countdown-default:uid-1");

        CreateSut("uid-1").SetCountdownDefault(false);
        CreateSut("uid-1").GetCountdownDefault().ShouldBeFalse();
    }
}
