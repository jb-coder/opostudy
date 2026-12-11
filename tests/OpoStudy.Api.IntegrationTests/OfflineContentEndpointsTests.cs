using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Contracts.Offline;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class OfflineContentEndpointsTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri ContentUri(Guid examId) => new($"/api/v1/exams/{examId}/offline-content", UriKind.Relative);

    private static HttpRequestMessage ConditionalRequest(Guid examId, string ifNoneMatch)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, ContentUri(examId));
        request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
        return request;
    }

    [Fact]
    public async Task GetOfflineContent_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ContentUri(Guid.NewGuid()), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetOfflineContent_UnknownExam_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(ContentUri(Guid.NewGuid()), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task GetOfflineContent_InactiveExam_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(ContentUri(content.InactiveExam.Id), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task GetOfflineContent_ActiveExam_ReturnsActiveQuestionsWithCorrectOptionAndETag()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(ContentUri(content.Exam.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<OfflineContentResponse>(Ct);
        body.ShouldNotBeNull();
        body.ExamId.ShouldBe(content.Exam.Id);
        body.Exam.Id.ShouldBe(content.Exam.Id);
        response.Headers.ETag?.Tag.ShouldBe($"\"{body.Version}\"");
        response.Headers.CacheControl?.NoCache.ShouldBeTrue();
        body.Version.ShouldMatch("^[0-9a-f]{64}$");

        body.Topics.Select(t => t.Number).ShouldBe([1, 2, 3]);
        body.Topics.Select(t => t.Id).ShouldBe([content.Topic1.Id, content.Topic2.Id, content.EmptyTopic.Id]);
        body.Topics[0].Section.ShouldBe("Block I");
        body.Topics[2].Questions.ShouldBeEmpty();

        var returned = body.Topics.SelectMany(t => t.Questions).ToList();
        returned.Count.ShouldBe(7);
        returned.ShouldContain(q => q.SourceUrl != null);
        returned.ShouldContain(q => q.SourceUrl == null);
        returned.Select(q => q.Id).ShouldNotContain(content.InactiveQuestionOf(content.Topic1).Id);
        foreach (var question in returned)
        {
            var seeded = content.Questions[question.Id];
            question.Statement.ShouldBe(seeded.Statement);
            question.Explanation.ShouldBe(seeded.Explanation);
            question.LegalReference.ShouldBe(seeded.LegalReference);
            question.SourceUrl.ShouldBe(seeded.SourceUrl);
            question.Options.Select(o => o.Order).ShouldBe([0, 1, 2, 3]);
            question.Options.Count(o => o.IsCorrect).ShouldBe(1);
            question.Options.Single(o => o.IsCorrect).Id.ShouldBe(seeded.CorrectOption.Id);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetOfflineContent_WithMatchingIfNoneMatch_Returns304WithoutBody(bool quoted)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var first = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        first.ShouldNotBeNull();

        using var request = ConditionalRequest(content.Exam.Id, quoted ? $"\"{first.Version}\"" : first.Version);
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotModified);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBeEmpty();
        response.Headers.ETag?.Tag.ShouldBe($"\"{first.Version}\"");
    }

    [Fact]
    public async Task GetOfflineContent_WithStaleIfNoneMatch_Returns200()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        using var request = ConditionalRequest(content.Exam.Id, "\"stale\"");
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private const string BoeSource = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565";

    private static ReviewSheet NewSheet(Guid examId, Guid topicId, string slug, string title, string cell = "10 días") =>
        ReviewSheet.Create(
            examId,
            topicId,
            slug,
            title,
            [BoeSource],
            new DateOnly(2026, 12, 11),
            [
                new ReviewSheetSection("Iniciación", ["Trámite", "Plazo"], [new ReviewSheetRow(["Subsanar", cell], "Art. 68.1 LPAC"), new ReviewSheetRow(["Resolver", "3 meses"], "Art. 21.3 LPAC")], "Nota"),
                new ReviewSheetSection("Instrucción", ["Trámite", "Plazo", "Cómputo"], [new ReviewSheetRow(["Alegaciones", "10 días", "Hábiles"], "Art. 82 LPAC")], null),
            ]);

    private async Task<string> AddSheetsAsync(SeededContent content)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.ReviewSheets.AddRange(
            NewSheet(content.Exam.Id, content.Topic2.Id, "ficha-b-tema-dos", "Zeta"),
            NewSheet(content.Exam.Id, content.Topic1.Id, "ficha-c-tema-uno", "beta"),
            NewSheet(content.Exam.Id, content.Topic1.Id, "ficha-a-tema-uno", "Alfa"));
        await db.SaveChangesAsync(Ct);
        return "ficha-a-tema-uno";
    }

    [Fact]
    public async Task GetOfflineContent_WithoutSheets_ReturnsEmptyList()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var body = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);

        body.ShouldNotBeNull().ReviewSheets.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public async Task GetOfflineContent_WithSheets_ReturnsThemOrderedByTopicNumberAndOrdinalTitle()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        await AddSheetsAsync(content);
        using var client = factory.CreateClientFor(NewUid());

        var body = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);

        var sheets = body.ShouldNotBeNull().ReviewSheets.ShouldNotBeNull();
        sheets.Select(s => s.Slug).ShouldBe(["ficha-a-tema-uno", "ficha-c-tema-uno", "ficha-b-tema-dos"]);
        sheets.Select(s => s.TopicNumber).ShouldBe([1, 1, 2]);
        var first = sheets[0];
        first.TopicId.ShouldBe(content.Topic1.Id);
        first.Title.ShouldBe("Alfa");
        first.Sources.ShouldBe([BoeSource]);
        first.SourceVerifiedOn.ShouldBe(new DateOnly(2026, 12, 11));
        first.Sections.Count.ShouldBe(2);
        first.Sections[0].Columns.ShouldBe(["Trámite", "Plazo"]);
        first.Sections[0].Note.ShouldBe("Nota");
        first.Sections[0].Rows.Select(r => r.Reference).ShouldBe(["Art. 68.1 LPAC", "Art. 21.3 LPAC"]);
        first.Sections[0].Rows[0].Cells.ShouldBe(["Subsanar", "10 días"]);
        first.Sections[1].Note.ShouldBeNull();
        first.Sections[1].Rows.ShouldHaveSingleItem().Cells.ShouldBe(["Alegaciones", "10 días", "Hábiles"]);
    }

    [Fact]
    public async Task GetOfflineContent_WithSheets_DoesNotReturnTheSheetsOfOtherExams()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            db.ReviewSheets.Add(NewSheet(content.OtherExam.Id, content.OtherExamTopic.Id, "ficha-otra", "Otra"));
            await db.SaveChangesAsync(Ct);
        }

        using var client = factory.CreateClientFor(NewUid());
        var body = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);

        body.ShouldNotBeNull().ReviewSheets.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public async Task GetOfflineContent_AfterChangingASheetCell_ChangesTheETag()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var slug = await AddSheetsAsync(content);
        using var client = factory.CreateClientFor(NewUid());
        var before = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        before.ShouldNotBeNull();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var sheet = await db.ReviewSheets.FirstAsync(s => s.ExamId == content.Exam.Id && s.Slug == slug, Ct);
            var changed = NewSheet(content.Exam.Id, sheet.TopicId, slug, sheet.Title, cell: "15 días");
            sheet.Update(sheet.TopicId, sheet.Title, sheet.Sources, sheet.SourceVerifiedOn, changed.Sections);
            await db.SaveChangesAsync(Ct);
        }

        using var request = ConditionalRequest(content.Exam.Id, $"\"{before.Version}\"");
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = await response.Content.ReadFromJsonAsync<OfflineContentResponse>(Ct);
        after.ShouldNotBeNull();
        after.Version.ShouldNotBe(before.Version);
        after.ReviewSheets.ShouldNotBeNull()[0].Sections[0].Rows[0].Cells[1].ShouldBe("15 días");
    }

    [Fact]
    public async Task GetOfflineContent_WithSheetsAndMatchingIfNoneMatch_Returns304()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        await AddSheetsAsync(content);
        using var client = factory.CreateClientFor(NewUid());
        var first = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        first.ShouldNotBeNull();

        using var request = ConditionalRequest(content.Exam.Id, $"\"{first.Version}\"");
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotModified);
    }

    [Fact]
    public async Task GetOfflineContent_AfterChangingAQuestionText_ChangesTheETag()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var before = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        before.ShouldNotBeNull();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var id = content.ActiveQuestionsOf(content.Topic2).First().Id;
            var question = await db.Questions.FirstAsync(q => q.Id == id, Ct);
            question.Update(
                question.TopicId!.Value,
                "Changed statement?",
                question.Explanation,
                question.LegalReference,
                [.. question.Options.Select(o => new AnswerOptionData(o.Text, o.IsCorrect))]);
            await db.SaveChangesAsync(Ct);
        }

        using var request = ConditionalRequest(content.Exam.Id, $"\"{before.Version}\"");
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = await response.Content.ReadFromJsonAsync<OfflineContentResponse>(Ct);
        after.ShouldNotBeNull();
        after.Version.ShouldNotBe(before.Version);
        response.Headers.ETag?.Tag.ShouldBe($"\"{after.Version}\"");
    }

    [Theory]
    [InlineData("W/\"{0}\"")]
    [InlineData("*")]
    [InlineData("\"other\", W/\"{0}\"")]
    public async Task GetOfflineContent_WithWeakOrWildcardIfNoneMatch_Returns304(string template)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var first = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        first.ShouldNotBeNull();

        using var request = ConditionalRequest(content.Exam.Id, string.Format(System.Globalization.CultureInfo.InvariantCulture, template, first.Version));
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotModified);
    }

    [Fact]
    public async Task GetOfflineContent_WildcardIfNoneMatchOnUnknownExam_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        using var request = ConditionalRequest(Guid.NewGuid(), "*");
        var response = await client.SendAsync(request, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task GetOfflineContent_AfterRenamingTheExam_ChangesTheETag()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var before = await client.GetFromJsonAsync<OfflineContentResponse>(ContentUri(content.Exam.Id), Ct);
        before.ShouldNotBeNull();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var exam = await db.Exams.FirstAsync(e => e.Id == content.Exam.Id, Ct);
            exam.Update($"{exam.Name} renamed", exam.Organization, exam.Group);
            await db.SaveChangesAsync(Ct);
        }

        using var request = ConditionalRequest(content.Exam.Id, $"\"{before.Version}\"");
        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = await response.Content.ReadFromJsonAsync<OfflineContentResponse>(Ct);
        after.ShouldNotBeNull();
        after.Version.ShouldNotBe(before.Version);
        after.Exam.Name.ShouldEndWith("renamed");
    }
}
