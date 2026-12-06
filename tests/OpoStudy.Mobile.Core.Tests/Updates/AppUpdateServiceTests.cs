using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.SystemInfo;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Updates;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Updates;

public sealed class AppUpdateServiceTests
{
    private static readonly Uri Download = new("https://example.com/releases");

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly IAppInfoProvider _appInfo = Substitute.For<IAppInfoProvider>();
    private readonly FakePreferencesStore _preferences = new();

    public AppUpdateServiceTests()
    {
        _appInfo.Version.Returns("0.8.0");
    }

    private AppUpdateService CreateSut(TimeSpan? timeout = null) =>
        new(_api, _appInfo, _preferences, NullLogger<AppUpdateService>.Instance, timeout);

    private void ApiReturns(string minimum, string latest) =>
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>()).Returns(new AppVersionResponse(minimum, latest, Download));

    [Fact]
    public async Task CheckAsync_BelowMinimum_ReturnsRequiredAndStoresResult()
    {
        ApiReturns("0.9.0", "0.9.0");
        var sut = CreateSut();

        var result = await sut.CheckAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(UpdateRequirement.Required);
        sut.Requirement.ShouldBe(UpdateRequirement.Required);
        sut.LatestVersion.ShouldBe("0.9.0");
        sut.DownloadUrl.ShouldBe(Download);
    }

    [Fact]
    public async Task CheckAsync_DownloadUrlNotHttps_DiscardsTheLink()
    {
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>())
            .Returns(new AppVersionResponse("0.9.0", "0.9.0", new Uri("http://example.com/releases")));
        var sut = CreateSut();

        var result = await sut.CheckAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(UpdateRequirement.Required);
        sut.DownloadUrl.ShouldBeNull();
    }

    [Fact]
    public async Task CheckAsync_NetworkError_ReturnsNone()
    {
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("offline"));

        var result = await CreateSut().CheckAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(UpdateRequirement.None);
    }

    [Fact]
    public async Task CheckAsync_HttpError_ReturnsNone()
    {
        var error = await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/v1/app-version"),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.InternalServerError),
            new RefitSettings());
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(error);

        var result = await CreateSut().CheckAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(UpdateRequirement.None);
    }

    [Fact]
    public async Task CheckAsync_ServerDoesNotAnswerInTime_ReturnsNone()
    {
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return null!;
        });

        var result = await CreateSut(TimeSpan.FromMilliseconds(50)).CheckAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(UpdateRequirement.None);
    }

    [Fact]
    public async Task CheckAsync_CallerCancels_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        _api.GetAppVersionAsync(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await cts.CancelAsync();
            call.Arg<CancellationToken>().ThrowIfCancellationRequested();
            return null!;
        });

        await Should.ThrowAsync<OperationCanceledException>(() => CreateSut().CheckAsync(cts.Token));
    }

    [Fact]
    public async Task ShouldShowUpdateNotice_Recommended_IsTrueUntilDismissed()
    {
        ApiReturns("0.1.0", "0.9.0");
        var sut = CreateSut();
        await sut.CheckAsync(TestContext.Current.CancellationToken);
        sut.ShouldShowUpdateNotice.ShouldBeTrue();

        sut.DismissUpdateNotice();

        sut.ShouldShowUpdateNotice.ShouldBeFalse();
        _preferences.GetString("update.dismissedVersion").ShouldBe("0.9.0");
    }

    [Fact]
    public async Task ShouldShowUpdateNotice_NewerLatestThanDismissed_ShowsAgain()
    {
        _preferences.SetString("update.dismissedVersion", "0.9.0");
        ApiReturns("0.1.0", "0.10.0");
        var sut = CreateSut();

        await sut.CheckAsync(TestContext.Current.CancellationToken);

        sut.ShouldShowUpdateNotice.ShouldBeTrue();
    }

    [Fact]
    public async Task ShouldShowUpdateNotice_SameVersionDismissedBefore_StaysHidden()
    {
        _preferences.SetString("update.dismissedVersion", "0.9.0");
        ApiReturns("0.1.0", "0.9.0");
        var sut = CreateSut();

        await sut.CheckAsync(TestContext.Current.CancellationToken);

        sut.ShouldShowUpdateNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task ShouldShowUpdateNotice_UpToDate_IsFalse()
    {
        ApiReturns("0.1.0", "0.8.0");
        var sut = CreateSut();

        await sut.CheckAsync(TestContext.Current.CancellationToken);

        sut.ShouldShowUpdateNotice.ShouldBeFalse();
    }
}
