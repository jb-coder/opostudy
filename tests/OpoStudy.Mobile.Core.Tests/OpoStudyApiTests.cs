using System.Net;
using System.Text;

using OpoStudy.Mobile.Core.Api;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class OpoStudyApiTests
{
    [Fact]
    public void Deserialize_UserProfileWithoutDesiredRetention_UsesDefault90()
    {
        const string json = """{"id":"3f2b1c0e-8a4d-4b6e-9c1a-2d5e7f8a9b0c","createdAt":"2026-01-15T10:00:00+00:00","activeExamId":null,"dailyGoal":20,"timeZone":"Europe/Madrid"}""";

        var profile = System.Text.Json.JsonSerializer.Deserialize(json, ApiJsonContext.Default.UserProfileResponse);

        profile.ShouldNotBeNull().DesiredRetentionPercent.ShouldBe(90);
        profile.DailyGoal.ShouldBe(20);
    }

    [Fact]
    public async Task GetVersionAsync_ValidResponse_CallsVersionRouteAndDeserializes()
    {
        using var handler = new StubHandler("""{"version":"0.1.0"}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.GetVersionAsync(TestContext.Current.CancellationToken);

        response.Version.ShouldBe("0.1.0");
        handler.LastRequestUri.ShouldBe(new Uri("http://localhost:5054/api/v1/version"));
    }

    [Fact]
    public async Task GetAppVersionAsync_ValidResponse_CallsAppVersionRouteAndDeserializes()
    {
        using var handler = new StubHandler("""{"minimumVersion":"0.8.0","latestVersion":"0.9.0","downloadUrl":"https://example.com/releases"}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.GetAppVersionAsync(TestContext.Current.CancellationToken);

        response.MinimumVersion.ShouldBe("0.8.0");
        response.LatestVersion.ShouldBe("0.9.0");
        response.DownloadUrl.ShouldBe(new Uri("https://example.com/releases"));
        handler.LastRequestUri.ShouldBe(new Uri("http://localhost:5054/api/v1/app-version"));
    }

    [Fact]
    public async Task GetActivityAsync_Dates_AreSentAsIsoWithFromAndToNames()
    {
        using var handler = new StubHandler("""{"today":"2026-11-24","dailyGoal":10,"days":[{"date":"2026-11-03","answeredCount":12,"goal":10,"goalMet":true,"protected":false,"xpEarned":160}]}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.GetActivityAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), TestContext.Current.CancellationToken);

        handler.LastRequestUri.ShouldBe(new Uri("http://localhost:5054/api/v1/me/activity?from=2026-11-01&to=2026-11-30"));
        response.Today.ShouldBe(new DateOnly(2026, 11, 24));
        response.Days.Single().XpEarned.ShouldBe(160);
    }

    [Fact]
    public async Task CreatePracticalCaseQuizAsync_PostsToTheCaseAndDeserializesTheStatement()
    {
        var caseId = Guid.NewGuid();
        var quizId = Guid.NewGuid();
        using var handler = new StubHandler(
            $$$"""{"id":"{{{quizId}}}","examId":"{{{Guid.NewGuid()}}}","topicId":null,"mode":"PracticalCase","startedAt":"2026-11-30T10:00:00+00:00","finishedAt":null,"correctCount":0,"incorrectCount":0,"questions":[],"practicalCase":{"id":"{{{caseId}}}","title":"Padron","statement":"Tablas"}}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.CreatePracticalCaseQuizAsync(caseId, TestContext.Current.CancellationToken);

        handler.LastRequestUri.ShouldBe(new Uri($"http://localhost:5054/api/v1/practical-cases/{caseId}/quizzes"));
        response.Mode.ShouldBe("PracticalCase");
        response.PracticalCase.ShouldNotBeNull().Statement.ShouldBe("Tablas");
    }

    [Fact]
    public async Task GetStatsAsync_ExamId_IsSentAsQueryAndDeserializes()
    {
        var examId = Guid.NewGuid();
        using var handler = new StubHandler(
            $$$"""{"examId":"{{{examId}}}","quizzes":{"answeredCount":4,"correctCount":3,"finishedQuizCount":1,"availableTopicCount":2,"topics":[]},"practicalCases":{"completedCount":0,"averagePercent":null,"bestScores":[],"recentScores":[]}}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.GetStatsAsync(examId, TestContext.Current.CancellationToken);

        handler.LastRequestUri.ShouldBe(new Uri($"http://localhost:5054/api/v1/me/stats?examId={examId}"));
        response.Quizzes.AnsweredCount.ShouldBe(4);
        response.PracticalCases.AveragePercent.ShouldBeNull();
    }

    [Fact]
    public async Task GetStatsAsync_WithPace_DeserializesWeeksAndTopicAverage()
    {
        var examId = Guid.NewGuid();
        using var handler = new StubHandler(
            $$$"""{"examId":"{{{examId}}}","quizzes":{"answeredCount":4,"correctCount":3,"finishedQuizCount":1,"availableTopicCount":2,"topics":[{"topicId":"{{{Guid.NewGuid()}}}","number":1,"title":"Tema 1","section":null,"answeredCount":4,"correctCount":3,"lastAnsweredAt":"2026-12-01T10:00:00+00:00","availableQuestionCount":5,"averageSeconds":45.5}]},"practicalCases":{"completedCount":0,"averagePercent":null,"bestScores":[],"recentScores":[]},"pace":{"timedAnswerCount":4,"averageSeconds":45.5,"examSecondsPerQuestion":60.0,"examQuestionCount":100,"examDurationMinutes":100,"weeks":[{"weekStart":"2026-11-30","timedAnswerCount":4,"averageSeconds":45.5},{"weekStart":"2026-12-07","timedAnswerCount":0,"averageSeconds":null}]}}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var response = await api.GetStatsAsync(examId, TestContext.Current.CancellationToken);

        response.Quizzes.Topics.Single().AverageSeconds.ShouldBe(45.5m);
        response.Pace.TimedAnswerCount.ShouldBe(4);
        response.Pace.ExamQuestionCount.ShouldBe(100);
        response.Pace.Weeks.Count.ShouldBe(2);
        response.Pace.Weeks[0].WeekStart.ShouldBe(new DateOnly(2026, 11, 30));
        response.Pace.Weeks[1].AverageSeconds.ShouldBeNull();
    }

    [Fact]
    public async Task GetMeAsync_ProfileJson_MapsDesiredRetention()
    {
        using var handler = new StubHandler("""{"id":"11111111-1111-1111-1111-111111111111","createdAt":"2026-03-05T10:00:00+00:00","activeExamId":null,"dailyGoal":10,"timeZone":"Europe/Madrid","desiredRetentionPercent":95}""");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        var me = await api.GetMeAsync(TestContext.Current.CancellationToken);

        me.DesiredRetentionPercent.ShouldBe(95);
    }

    [Fact]
    public async Task UpdateDesiredRetentionAsync_Request_PutsCamelCaseBody()
    {
        using var handler = new StubHandler("");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5054") };
        var api = RestService.ForGenerated<IOpoStudyApi>(client, ApiJsonContext.Default);

        await api.UpdateDesiredRetentionAsync(new OpoStudy.Contracts.Progress.UpdateDesiredRetentionRequest(85), TestContext.Current.CancellationToken);

        handler.LastMethod.ShouldBe(HttpMethod.Put);
        handler.LastRequestUri.ShouldBe(new Uri("http://localhost:5054/api/v1/me/desired-retention"));
        handler.LastBody.ShouldBe("""{"desiredRetentionPercent":85}""");
    }

    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }
        public HttpMethod? LastMethod { get; private set; }
        public string? LastBody { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastMethod = request.Method;
            LastBody = request.Content?.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }
}