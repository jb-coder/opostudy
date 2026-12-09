using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class ExamDateViewModelTests
{
    private static readonly Guid ExamId = Guid.NewGuid();

    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();

    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private readonly OfflineDoubles _offline = new();

    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 24, 10, 0, 0, TimeSpan.Zero));

    private ExamDateViewModel CreateSut(string? savedDate = null, string? today = null)
    {
        var sut = new ExamDateViewModel(_api, _navigation, _dialogs, _time, _offline.State, _announcer, NullLogger<ExamDateViewModel>.Instance);
        var query = new Dictionary<string, object> { [QueryKeys.ExamId] = ExamId, [QueryKeys.ExamName] = "Programador C1" };
        if (savedDate is not null)
        {
            query[QueryKeys.ExamDate] = savedDate;
        }

        if (today is not null)
        {
            query[QueryKeys.Today] = today;
        }

        sut.ApplyQuery(query);
        return sut;
    }

    [Fact]
    public void ApplyQuery_NoSavedDate_DefaultsToNinetyDaysAndHidesRemove()
    {
        var sut = CreateSut();

        sut.Date.ShouldBe(new DateTime(2027, 2, 22));
        sut.HasSavedDate.ShouldBeFalse();
        sut.RemoveDateCommand.CanExecute(null).ShouldBeFalse();
        sut.MinimumDate.ShouldBe(new DateTime(2026, 11, 24));
        sut.MaximumDate.ShouldBe(new DateTime(2026, 11, 24).AddDays(1095));
    }

    [Fact]
    public void ApplyQuery_ServerTodayDiffersFromDevice_UsesServerToday()
    {
        var sut = CreateSut(today: "2026-11-20");

        sut.MinimumDate.ShouldBe(new DateTime(2026, 11, 20));
        sut.MaximumDate.ShouldBe(new DateTime(2026, 11, 20).AddDays(1095));
        sut.Date.ShouldBe(new DateTime(2026, 11, 20).AddDays(90));
    }

    [Fact]
    public void ApplyQuery_SavedDateBeforeServerToday_ClampsToServerToday()
    {
        var sut = CreateSut("2026-11-22", "2026-11-25");

        sut.Date.ShouldBe(new DateTime(2026, 11, 25));
    }

    [Fact]
    public void ApplyQuery_InvalidServerToday_FallsBackToDeviceDate()
    {
        var sut = CreateSut(today: "not-a-date");

        sut.MinimumDate.ShouldBe(new DateTime(2026, 11, 24));
    }

    [Fact]
    public void ApplyQuery_SavedDate_UsesItAndAllowsRemove()
    {
        var sut = CreateSut("2026-12-20");

        sut.Date.ShouldBe(new DateTime(2026, 12, 20));
        sut.HasSavedDate.ShouldBeTrue();
        sut.RemoveDateCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public void ApplyQuery_SavedDateInThePast_ClampsToToday()
    {
        var sut = CreateSut("2026-11-01");

        sut.Date.ShouldBe(new DateTime(2026, 11, 24));
    }

    [Fact]
    public async Task SaveCommand_ChosenDate_SendsPutAndGoesBack()
    {
        var sut = CreateSut();
        sut.Date = new DateTime(2026, 12, 31);

        await sut.SaveCommand.ExecuteAsync(null);

        await _api.Received(1).UpdateExamDateAsync(ExamId, Arg.Is<UpdateExamDateRequest>(r => r.Date == new DateOnly(2026, 12, 31)), Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Back);
        sut.HasError.ShouldBeFalse();
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task SaveCommand_ApiFails_ShowsErrorAndStays()
    {
        var error = new HttpRequestException("boom", null, System.Net.HttpStatusCode.InternalServerError);
        _api.UpdateExamDateAsync(Arg.Any<Guid>(), Arg.Any<UpdateExamDateRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(error);
        var sut = CreateSut();

        await sut.SaveCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(ApiErrorMessages.From(error));
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task RemoveDateCommand_Confirmed_SendsDeleteAndGoesBack()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = CreateSut("2026-12-20");

        await sut.RemoveDateCommand.ExecuteAsync(null);

        await _api.Received(1).DeleteExamDateAsync(ExamId, Arg.Any<CancellationToken>());
        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task RemoveDateCommand_ConfirmationCancelled_DoesNotDelete()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var sut = CreateSut("2026-12-20");

        await sut.RemoveDateCommand.ExecuteAsync(null);

        await _api.DidNotReceive().DeleteExamDateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
    }

    [Fact]
    public async Task RemoveDateCommand_ApiFails_ShowsError()
    {
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var error = new HttpRequestException("boom", null, System.Net.HttpStatusCode.InternalServerError);
        _api.DeleteExamDateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(error);
        var sut = CreateSut("2026-12-20");

        await sut.RemoveDateCommand.ExecuteAsync(null);

        sut.ErrorMessage.ShouldBe(ApiErrorMessages.From(error));
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
    }

    [Fact]
    public void Commands_Offline_AreDisabled()
    {
        _offline.Network.HasInternet.Returns(false);
        var sut = CreateSut("2026-12-20");

        sut.SaveCommand.CanExecute(null).ShouldBeFalse();
        sut.RemoveDateCommand.CanExecute(null).ShouldBeFalse();
    }
}
