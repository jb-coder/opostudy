using System.Text.Json;

using OpoStudy.Contracts.DailySessions;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class OfflineJsonContextTests
{
    [Fact]
    public void OfflineContentResponse_RoundTrip_KeepsEverythingIncludingTheCorrectOption()
    {
        var content = OfflineTestData.Content(topics: 1, questionsPerTopic: 2);

        var json = JsonSerializer.Serialize(content, ApiJsonContext.Default.OfflineContentResponse);
        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.OfflineContentResponse);

        json.ShouldContain("\"isCorrect\":true");
        json.ShouldContain("\"examId\"");
        back.ShouldNotBeNull();
        back.Version.ShouldBe(content.Version);
        back.Exam.ShouldBe(content.Exam);
        back.Topics[0].Questions[1].LegalReference.ShouldBe(content.Topics[0].Questions[1].LegalReference);
        back.Topics[0].Questions[1].Options.Select(o => (o.Id, o.IsCorrect)).ShouldBe(content.Topics[0].Questions[1].Options.Select(o => (o.Id, o.IsCorrect)));
    }

    [Fact]
    public void SyncQuizRequest_RoundTrip_UsesCamelCaseAndKeepsTimes()
    {
        var at = new DateTimeOffset(2026, 3, 1, 7, 30, 0, TimeSpan.Zero);
        var request = new SyncQuizRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            "Random",
            at,
            [Guid.NewGuid(), Guid.NewGuid()],
            [new SyncAnswerRequest(Guid.NewGuid(), Guid.NewGuid(), at.AddMinutes(1))]);

        var json = JsonSerializer.Serialize(request, ApiJsonContext.Default.SyncQuizRequest);
        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.SyncQuizRequest);

        json.ShouldContain("\"questionIds\"");
        json.ShouldContain("\"answeredAt\"");
        back.ShouldNotBeNull();
        back.Id.ShouldBe(request.Id);
        back.TopicId.ShouldBeNull();
        back.StartedAt.ShouldBe(at);
        back.QuestionIds.ShouldBe(request.QuestionIds);
        back.Answers.ShouldBe(request.Answers);
    }

    [Fact]
    public void SyncQuizResponse_Deserialize_ReadsTheServerPayload()
    {
        var quizId = Guid.NewGuid();
        var json = $$"""{"quizId":"{{quizId}}","acceptedCount":2,"duplicateCount":1,"rejectedCount":0,"xpEarned":15,"quizFinished":true}""";

        var response = JsonSerializer.Deserialize(json, ApiJsonContext.Default.SyncQuizResponse);

        response.ShouldBe(new SyncQuizResponse(quizId, 2, 1, 0, 15, true));
    }

    [Fact]
    public void DailySessionResponse_Deserialize_MapsEverything()
    {
        const string json = """
            {"examId":"11111111-1111-1111-1111-111111111111","today":"2026-11-20","size":10,"questionCount":3,"dueCount":1,"mistakeCount":1,"unseenCount":1,"practiceCount":0,"dailyGoal":10,"answeredToday":4,"goalMetToday":false,
            "items":[{"questionId":"22222222-2222-2222-2222-222222222222","topicId":"33333333-3333-3333-3333-333333333333","source":"Due"}]}
            """;

        var session = JsonSerializer.Deserialize(json, ApiJsonContext.Default.DailySessionResponse);

        session.ShouldNotBeNull();
        session.Today.ShouldBe(new DateOnly(2026, 11, 20));
        (session.Size, session.QuestionCount, session.DueCount, session.AnsweredToday).ShouldBe((10, 3, 1, 4));
        session.Items.Single().Source.ShouldBe("Due");
    }

    [Fact]
    public void DailySessionResponse_RoundTrip_KeepsTheItems()
    {
        var session = new DailySessionResponse(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 20),
            5,
            1,
            0,
            0,
            0,
            1,
            10,
            0,
            false,
            [new DailySessionItemResponse(Guid.NewGuid(), Guid.NewGuid(), "Practice")]);

        var back = JsonSerializer.Deserialize(JsonSerializer.Serialize(session, ApiJsonContext.Default.DailySessionResponse), ApiJsonContext.Default.DailySessionResponse);

        back.ShouldNotBeNull();
        back.Items.ShouldBe(session.Items);
        back.PracticeCount.ShouldBe(1);
    }

    [Fact]
    public void SyncAnswerRequest_WithTimeSpent_SerializesItAsTimeSpentMs()
    {
        var request = new SyncQuizRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            "Random",
            DateTimeOffset.UtcNow,
            [],
            [new SyncAnswerRequest(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, null, 48_000)]);

        var json = JsonSerializer.Serialize(request, ApiJsonContext.Default.SyncQuizRequest);
        var back = JsonSerializer.Deserialize(json, ApiJsonContext.Default.SyncQuizRequest);

        json.ShouldContain("\"timeSpentMs\":48000");
        back.ShouldNotBeNull().Answers.Single().TimeSpentMs.ShouldBe(48_000);
    }

    [Fact]
    public void SubmitAnswerRequest_WithTimeSpent_SerializesItAsTimeSpentMs()
    {
        var json = JsonSerializer.Serialize(new SubmitAnswerRequest(Guid.NewGuid(), Guid.NewGuid(), null, 1_500), ApiJsonContext.Default.SubmitAnswerRequest);

        json.ShouldContain("\"timeSpentMs\":1500");
    }
}
