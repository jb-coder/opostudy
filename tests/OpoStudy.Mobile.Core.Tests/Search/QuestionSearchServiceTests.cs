using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Questions;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.Search;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Search;

public sealed class QuestionSearchServiceTests
{
    private readonly Guid _examId = Guid.NewGuid();
    private readonly IOpoStudyApi _api = Substitute.For<IOpoStudyApi>();
    private readonly IOfflineQuestionSearch _offlineSearch = Substitute.For<IOfflineQuestionSearch>();
    private readonly IQuestionNoteSync _sync = Substitute.For<IQuestionNoteSync>();
    private readonly OfflineDoubles _offline = new();
    private readonly QuestionSearchService _sut;

    public QuestionSearchServiceTests()
    {
        _sut = new QuestionSearchService(_api, _offlineSearch, _sync, _offline.State, NullLogger<QuestionSearchService>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static QuestionSearchResponse Response(int count) =>
        new([.. Enumerable.Range(1, count).Select(n => new QuestionSearchResultResponse(Guid.NewGuid(), Guid.NewGuid(), 1, "T", $"P{n}", [], null, null, null))], false);

    [Fact]
    public async Task SearchAsync_Online_AsksTheServerAfterSendingThePendingNotes()
    {
        var response = Response(2);
        _api.SearchQuestionsAsync(_examId, "silencio", Arg.Any<CancellationToken>()).Returns(response);

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result.Response.ShouldBe(response);
        result.IsOffline.ShouldBeFalse();
        Received.InOrder(() =>
        {
            _sync.FlushAsync(Arg.Any<CancellationToken>());
            _api.SearchQuestionsAsync(_examId, "silencio", Arg.Any<CancellationToken>());
        });
        await _offlineSearch.DidNotReceiveWithAnyArgs().SearchAsync(default, default!, Ct);
    }

    [Fact]
    public async Task SearchAsync_SendingTheNotesFails_StillSearchesOnline()
    {
        _sync.FlushAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        _api.SearchQuestionsAsync(_examId, "silencio", Arg.Any<CancellationToken>()).Returns(Response(1));

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result.IsOffline.ShouldBeFalse();
    }

    [Fact]
    public async Task SearchAsync_Offline_SearchesTheCopyWithoutCallingTheServer()
    {
        _offline.Network.HasInternet.Returns(false);
        var local = Response(3);
        _offlineSearch.SearchAsync(_examId, "silencio", Arg.Any<CancellationToken>()).Returns(local);

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result.Response.ShouldBe(local);
        result.IsOffline.ShouldBeTrue();
        await _api.DidNotReceiveWithAnyArgs().SearchQuestionsAsync(default, default!, Ct);
        await _sync.DidNotReceiveWithAnyArgs().FlushAsync(Ct);
    }

    [Fact]
    public async Task SearchAsync_ConnectivityFailure_FallsBackToTheCopyAndReportsOffline()
    {
        _api.SearchQuestionsAsync(_examId, "silencio", Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var local = Response(1);
        _offlineSearch.SearchAsync(_examId, "silencio", Arg.Any<CancellationToken>()).Returns(local);

        var result = await _sut.SearchAsync(_examId, "silencio", Ct);

        result.IsOffline.ShouldBeTrue();
        result.Response.ShouldBe(local);
        _offline.State.IsOffline.ShouldBeTrue();
    }

    [Fact]
    public async Task SearchAsync_ServerAnswersWithAnError_Propagates()
    {
        var error = await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Get, "http://x/"),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.BadRequest),
            new RefitSettings());
        _api.SearchQuestionsAsync(_examId, "silencio", Arg.Any<CancellationToken>()).ThrowsAsync(error);

        await Should.ThrowAsync<ApiException>(() => _sut.SearchAsync(_examId, "silencio", Ct));
        await _offlineSearch.DidNotReceiveWithAnyArgs().SearchAsync(default, default!, Ct);
    }

    [Fact]
    public async Task SearchAsync_OfflineWithoutCopy_ThrowsWithTheNoCopyMessage()
    {
        _offline.Network.HasInternet.Returns(false);
        _offlineSearch.SearchAsync(_examId, "silencio", Arg.Any<CancellationToken>()).Returns((QuestionSearchResponse?)null);

        var ex = await Should.ThrowAsync<QuestionSearchException>(() => _sut.SearchAsync(_examId, "silencio", Ct));

        ex.Message.ShouldBe("Sin conexión y sin copia descargada de esta oposición.");
    }
}
