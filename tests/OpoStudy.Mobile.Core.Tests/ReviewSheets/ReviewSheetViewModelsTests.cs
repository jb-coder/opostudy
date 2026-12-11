using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Exams;
using OpoStudy.Contracts.Offline;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.Exams;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.ReviewSheets;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.Tests.Offline;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.ReviewSheets;

public sealed class ReviewSheetViewModelsTests
{
    private const string Boe = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565";

    private static readonly Guid ExamId = Guid.Parse("11111111-0000-0000-0000-000000000001");

    private readonly OfflineDoubles _offline = new();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly IExternalLinkOpener _linkOpener = Substitute.For<IExternalLinkOpener>();
    private readonly IScreenReaderAnnouncer _announcer = Substitute.For<IScreenReaderAnnouncer>();

    private static ReviewSheetResponse Sheet(string title, int topicNumber, Guid? id = null, IReadOnlyList<string>? sources = null) =>
        new(
            id ?? Guid.NewGuid(),
            Guid.NewGuid(),
            topicNumber,
            "slug-" + title.ToLowerInvariant(),
            title,
            sources ?? [Boe],
            new DateOnly(2026, 12, 11),
            [
                new ReviewSheetSectionResponse(
                    "Iniciación",
                    ["Trámite", "Plazo", "Cómputo"],
                    [new ReviewSheetRowResponse(["Subsanar", "10 días", "Hábiles"], "Art. 68.1 LPAC")],
                    "Una nota"),
                new ReviewSheetSectionResponse("Instrucción", ["Trámite", "Plazo"], [new ReviewSheetRowResponse(["Alegaciones", "10 días"], "Art. 82 LPAC")], null),
            ]);

    private static OfflineContentResponse Content(params ReviewSheetResponse[] sheets) =>
        OfflineTestData.Content() with { ReviewSheets = sheets };

    private ReviewSheetsViewModel CreateList()
    {
        var sut = new ReviewSheetsViewModel(_offline.Content, _navigation, _offline.State, _announcer, NullLogger<ReviewSheetsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = ExamId, [QueryKeys.ExamName] = "Programador C1" });
        return sut;
    }

    private ReviewSheetViewModel CreateDetail(Guid sheetId)
    {
        var sut = new ReviewSheetViewModel(_offline.Content, _navigation, _dialogs, _linkOpener, _announcer, NullLogger<ReviewSheetViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = ExamId, [QueryKeys.ReviewSheetId] = sheetId });
        return sut;
    }

    private void GivenOffline() => _offline.Network.HasInternet.Returns(false);

    // List

    [Fact]
    public async Task OnAppearingAsync_Online_RefreshesThenListsTheSheetsGroupedByTopic()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>())
            .Returns(Content(Sheet("Zeta", 2), Sheet("Beta", 1), Sheet("Alfa", 1)));
        var sut = CreateList();

        await sut.OnAppearingAsync();

        await _offline.Content.Received(1).RefreshAsync(ExamId, Arg.Any<CancellationToken>());
        sut.Groups.Select(g => g.Title).ShouldBe(["Tema 1", "Tema 2"]);
        sut.Groups[0].Select(i => i.Title).ShouldBe(["Alfa", "Beta"]);
        sut.Groups[0][0].Details.ShouldBe("2 secciones");
        sut.IsEmpty.ShouldBeFalse();
        sut.NeedsConnection.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_Offline_ReadsTheLocalCopyWithoutRefreshing()
    {
        GivenOffline();
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content(Sheet("Alfa", 1)));
        var sut = CreateList();

        await sut.OnAppearingAsync();

        await _offline.Content.DidNotReceive().RefreshAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        sut.Groups.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task OnAppearingAsync_NoLocalCopyAndOffline_ShowsTheNeedsConnectionState()
    {
        GivenOffline();
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns((OfflineContentResponse?)null);
        var sut = CreateList();

        await sut.OnAppearingAsync();

        sut.NeedsConnection.ShouldBeTrue();
        sut.IsEmpty.ShouldBeFalse();
        sut.Groups.ShouldBeEmpty();
        _announcer.Received(1).Announce(ReviewSheetTexts.NeedsConnection);
    }

    [Fact]
    public async Task OnAppearingAsync_CopyWithoutSheets_ShowsTheEmptyState()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content());
        var sut = CreateList();

        await sut.OnAppearingAsync();

        sut.IsEmpty.ShouldBeTrue();
        sut.NeedsConnection.ShouldBeFalse();
        _announcer.Received(1).Announce(ReviewSheetTexts.NoSheets);
    }

    [Fact]
    public async Task OnAppearingAsync_CopyStoredByAnOlderVersion_ShowsTheEmptyList()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(OfflineTestData.Content() with { ReviewSheets = null });
        var sut = CreateList();

        await sut.OnAppearingAsync();

        sut.IsEmpty.ShouldBeTrue();
        sut.Groups.ShouldBeEmpty();
        sut.HasError.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_StoreFails_ShowsAnError()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        var sut = CreateList();

        await sut.OnAppearingAsync();

        sut.ErrorMessage.ShouldBe(ReviewSheetTexts.LoadFailed);
        sut.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task OpenSheetCommand_Executed_NavigatesWithExamAndSheetIds()
    {
        var sheet = Sheet("Alfa", 1);
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content(sheet));
        var sut = CreateList();
        await sut.OnAppearingAsync();

        await sut.OpenSheetCommand.ExecuteAsync(sut.Groups[0][0]);

        await _navigation.Received(1).GoToAsync(
            Routes.ReviewSheet,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.ExamId] == ExamId && (Guid)q[QueryKeys.ReviewSheetId] == sheet.Id));
    }

    // Detail

    [Fact]
    public async Task OnAppearingAsync_SheetFound_ShowsTitleVerifiedDateSourcesAndSections()
    {
        var sheet = Sheet("Plazos", 1);
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content(Sheet("Otra", 1), sheet));
        var sut = CreateDetail(sheet.Id);

        await sut.OnAppearingAsync();

        await _offline.Content.DidNotReceive().RefreshAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        sut.NotFound.ShouldBeFalse();
        sut.Title.ShouldBe("Plazos");
        sut.VerifiedText.ShouldBe("Comprobada con el BOE el 11/12/2026");
        sut.Sources.ShouldHaveSingleItem().Text.ShouldBe("Ver en el BOE");
        sut.Sections.Select(s => s.Title).ShouldBe(["Iniciación", "Instrucción"]);
        sut.Sections[0].Note.ShouldBe("Una nota");
        sut.Sections[0].HasNote.ShouldBeTrue();
        sut.Sections[1].HasNote.ShouldBeFalse();
    }

    [Fact]
    public async Task OnAppearingAsync_SeveralSources_NumbersTheirLabels()
    {
        var sheet = Sheet("Plazos", 1, sources: [Boe, "https://www.boe.es/buscar/act.php?id=BOE-A-1985-5392"]);
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content(sheet));
        var sut = CreateDetail(sheet.Id);

        await sut.OnAppearingAsync();

        sut.Sources.Select(s => s.Text).ShouldBe(["Ver en el BOE (1 de 2)", "Ver en el BOE (2 de 2)"]);
    }

    [Fact]
    public async Task OnAppearingAsync_SheetMissing_ShowsTheNotFoundState()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns(Content(Sheet("Otra", 1)));
        var sut = CreateDetail(Guid.NewGuid());

        await sut.OnAppearingAsync();

        sut.NotFound.ShouldBeTrue();
        sut.NotFoundText.ShouldBe(ReviewSheetTexts.SheetNotFound);
        sut.Sections.ShouldBeEmpty();
        _announcer.Received(1).Announce(ReviewSheetTexts.SheetNotFound);
    }

    [Fact]
    public async Task OnAppearingAsync_NoLocalCopy_ShowsTheNotFoundState()
    {
        _offline.Content.GetAsync(ExamId, Arg.Any<CancellationToken>()).Returns((OfflineContentResponse?)null);
        var sut = CreateDetail(Guid.NewGuid());

        await sut.OnAppearingAsync();

        sut.NotFound.ShouldBeTrue();
    }

    [Fact]
    public async Task GoBackCommand_Executed_PopsThePage()
    {
        var sut = CreateDetail(Guid.NewGuid());

        await sut.GoBackCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(Routes.Back);
    }

    [Fact]
    public async Task OpenSourceCommand_BoeLink_OpensItInTheBrowser()
    {
        var sut = CreateDetail(Guid.NewGuid());

        await sut.OpenSourceCommand.ExecuteAsync(Boe);

        await _linkOpener.Received(1).OpenAsync(new Uri(Boe));
    }

    [Theory]
    [InlineData("https://example.org/x")]
    [InlineData("http://www.boe.es/x")]
    [InlineData(null)]
    public async Task OpenSourceCommand_LinkNotAllowed_ShowsAnAlertAndOpensNothing(string? url)
    {
        var sut = CreateDetail(Guid.NewGuid());

        await sut.OpenSourceCommand.ExecuteAsync(url);

        await _linkOpener.DidNotReceive().OpenAsync(Arg.Any<Uri>());
        await _dialogs.Received(1).AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
    }

    [Fact]
    public async Task OpenSourceCommand_OpenerFails_ShowsAnAlert()
    {
        _linkOpener.OpenAsync(Arg.Any<Uri>()).ThrowsAsync(new InvalidOperationException("no browser"));
        var sut = CreateDetail(Guid.NewGuid());

        await sut.OpenSourceCommand.ExecuteAsync(Boe);

        await _dialogs.Received(1).AlertAsync(SourceLinkTexts.OpenFailedTitle, SourceLinkTexts.OpenFailed);
    }

    // Row items

    [Fact]
    public void From_Row_BuildsHeadingDetailsAndDescription()
    {
        var item = ReviewSheetRowItem.From(["Trámite", "Plazo", "Cómputo"], new ReviewSheetRowResponse(["Subsanar", "10 días", "Hábiles"], "Art. 68.1 LPAC"));

        item.Heading.ShouldBe("Subsanar");
        item.Details.ShouldBe([new ReviewSheetDetail("Plazo", "10 días"), new ReviewSheetDetail("Cómputo", "Hábiles")]);
        item.Details[0].Text.ShouldBe("Plazo: 10 días");
        item.Reference.ShouldBe("Art. 68.1 LPAC");
        item.Description.ShouldBe("Trámite: Subsanar. Plazo: 10 días. Cómputo: Hábiles. Fuente: Art. 68.1 LPAC.");
    }

    [Fact]
    public void From_TwoColumnRow_HasOneDetail()
    {
        var item = ReviewSheetRowItem.From(["Órgano", "Mayoría"], new ReviewSheetRowResponse(["Pleno", "Absoluta"], "Art. 47 LBRL"));

        item.Details.ShouldHaveSingleItem().Text.ShouldBe("Mayoría: Absoluta");
        item.Description.ShouldBe("Órgano: Pleno. Mayoría: Absoluta. Fuente: Art. 47 LBRL.");
    }

    [Fact]
    public void From_RowWithFewerCellsThanColumns_IgnoresTheMissingOnes()
    {
        var item = ReviewSheetRowItem.From(["A", "B", "C"], new ReviewSheetRowResponse(["x", "y"], "Art. 1"));

        item.Details.ShouldHaveSingleItem().Column.ShouldBe("B");
        item.Description.ShouldBe("A: x. B: y. Fuente: Art. 1.");
    }

    [Theory]
    [InlineData(1, "1 sección")]
    [InlineData(3, "3 secciones")]
    public void SectionCount_Count_UsesSingularOrPlural(int count, string expected) =>
        ReviewSheetTexts.SectionCount(count).ShouldBe(expected);

    [Fact]
    public void OfflineContentResponse_StoredPayloadWithSheets_RoundTripsThroughTheJsonContext()
    {
        var content = Content(Sheet("Alfa", 1));

        var json = System.Text.Json.JsonSerializer.Serialize(content, ApiJsonContext.Default.OfflineContentResponse);
        var back = System.Text.Json.JsonSerializer.Deserialize(json, ApiJsonContext.Default.OfflineContentResponse);

        back.ShouldNotBeNull().ReviewSheets.ShouldNotBeNull().ShouldHaveSingleItem().Sections[0].Rows[0].Cells[1].ShouldBe("10 días");
    }

    [Fact]
    public void OfflineContentResponse_PayloadStoredBeforeSheetsExisted_DeserializesWithNullSheets()
    {
        var content = OfflineTestData.Content();
        var json = System.Text.Json.JsonSerializer.Serialize(content with { ReviewSheets = null }, ApiJsonContext.Default.OfflineContentResponse);
        var legacy = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        legacy.Remove("reviewSheets").ShouldBeTrue();

        var back = System.Text.Json.JsonSerializer.Deserialize(legacy.ToJsonString(), ApiJsonContext.Default.OfflineContentResponse);

        back.ShouldNotBeNull().ReviewSheets.ShouldBeNull();
    }

    // Topics

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenReviewSheetsCommand_WithOrWithoutConnection_NavigatesWithExamIdAndName(bool online)
    {
        _offline.Network.HasInternet.Returns(online);
        var api = Substitute.For<IOpoStudyApi>();
        api.GetTopicsAsync(ExamId, Arg.Any<CancellationToken>()).Returns([new TopicResponse(Guid.NewGuid(), 1, "Tema 1. A", null, 10)]);
        var sut = new TopicsViewModel(
            api,
            _navigation,
            Substitute.For<ISelectedExamStore>(),
            _offline.Content,
            _offline.Quizzes,
            _offline.State,
            _announcer,
            Substitute.For<IQuestionNoteStore>(),
            NullLogger<TopicsViewModel>.Instance);
        sut.ApplyQuery(new Dictionary<string, object> { [QueryKeys.ExamId] = ExamId, [QueryKeys.ExamName] = "Programador C1" });

        await sut.OpenReviewSheetsCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(
            Routes.ReviewSheets,
            Arg.Is<IReadOnlyDictionary<string, object>>(q => (Guid)q[QueryKeys.ExamId] == ExamId && (string)q[QueryKeys.ExamName] == "Programador C1"));
    }
}
