using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Updates;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Updates;

public sealed class UpdateRequiredViewModelTests
{
    private static readonly Uri Download = new("https://example.com/releases");

    private readonly IAppUpdateService _updates = Substitute.For<IAppUpdateService>();
    private readonly IAppInfoProvider _appInfo = Substitute.For<IAppInfoProvider>();
    private readonly IExternalLinkOpener _linkOpener = Substitute.For<IExternalLinkOpener>();
    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    public UpdateRequiredViewModelTests()
    {
        _appInfo.Version.Returns("0.8.0");
        _updates.LatestVersion.Returns("0.9.0");
        _updates.DownloadUrl.Returns(Download);
    }

    private UpdateRequiredViewModel CreateSut() =>
        new(_updates, _appInfo, _linkOpener, _announcer, NullLogger<UpdateRequiredViewModel>.Instance);

    [Fact]
    public void Message_Always_MentionsCurrentAndLatestVersions()
    {
        var sut = CreateSut();

        sut.Message.ShouldBe("Esta versión de OpoStudy (0.8.0) ya no es compatible. Descarga la versión 0.9.0 para seguir estudiando.");
    }

    [Fact]
    public async Task DownloadCommand_Executed_OpensDownloadLink()
    {
        await CreateSut().DownloadCommand.ExecuteAsync(null);

        await _linkOpener.Received(1).OpenAsync(Download);
    }

    [Fact]
    public async Task DownloadCommand_OpenFails_ShowsErrorMessage()
    {
        _linkOpener.OpenAsync(Arg.Any<Uri>()).ThrowsAsync(new InvalidOperationException());
        var sut = CreateSut();

        await sut.DownloadCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe("No se ha podido abrir el enlace de descarga.");
    }
}
