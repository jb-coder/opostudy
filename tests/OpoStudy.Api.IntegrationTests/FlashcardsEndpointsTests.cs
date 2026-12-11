using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using OpoStudy.Api.Features.Flashcards;
using OpoStudy.Contracts.Flashcards;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Contracts.Users;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;
using OpoStudy.Domain.Users;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class FlashcardsEndpointsTests(ApiFactory factory)
{
    private static readonly Uri ReviewUri = new("/api/v1/flashcards/reviews", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);

    private static readonly DateTimeOffset Start = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2026, 1, 15);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri DeckUri(Guid examId, string query = "") => new($"/api/v1/exams/{examId}/flashcards{query}", UriKind.Relative);

    // ---- GET deck ----

    [Fact]
    public async Task GetFlashcards_AllByTopic_ReturnsOnlyActiveQuestionsOfTheTopicWithoutRepeats()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, $"?topicId={content.Topic1.Id}"));

        var expected = content.ActiveQuestionsOf(content.Topic1).Select(q => q.Id).Order().ToList();
        deck.Cards.Select(c => c.QuestionId).Order().ShouldBe(expected);
        deck.Cards.ShouldAllBe(c => c.TopicId == content.Topic1.Id && c.TopicName == content.Topic1.Title);
        deck.ExcludedCount.ShouldBe(0);
        var card = deck.Cards.Single(c => c.QuestionId == expected.First(id => content.Questions[id].Statement.EndsWith("0?", StringComparison.Ordinal)));
        var question = content.Questions[card.QuestionId];
        card.Statement.ShouldBe(question.Statement);
        card.Answer.ShouldBe(question.CorrectOption.Text);
        card.Explanation.ShouldBe(question.Explanation);
        card.LegalReference.ShouldBe(question.LegalReference);
    }

    [Fact]
    public async Task GetFlashcards_AllByExam_ReturnsActiveQuestionsOfTheExamTrimmedToCount()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var all = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?count=100"));
        var trimmed = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?count=3"));

        var examQuestions = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).Select(q => q.Id).Order().ToList();
        all.Cards.Select(c => c.QuestionId).Order().ShouldBe(examQuestions);
        trimmed.Cards.Count.ShouldBe(3);
        trimmed.Cards.Select(c => c.QuestionId).Distinct().Count().ShouldBe(3);
        trimmed.Cards.ShouldAllBe(c => examQuestions.Contains(c.QuestionId));
    }

    [Fact]
    public async Task GetFlashcards_NotEligibleQuestion_IsExcludedAndCounted()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        var seeded = await AddQuestionAsync(app, content.Topic2.Id, "¿Cuál es incorrecta?", "Una respuesta", "bad");
        var allAnswers = await AddQuestionAsync(app, content.Topic2.Id, "¿Qué opción es la válida?", "Todas las anteriores", "all");

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, $"?topicId={content.Topic2.Id}&count=100"));

        deck.Cards.Select(c => c.QuestionId).ShouldNotContain(seeded);
        deck.Cards.Select(c => c.QuestionId).ShouldNotContain(allAnswers);
        deck.Cards.Count.ShouldBe(3);
        deck.ExcludedCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetFlashcards_MoreIneligibleThanOneBatch_KeepsScanningAndCountsExcluded()
    {
        var (app, _, content, _, _) = await StartAsync();
        await using var host = app;
        var small = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<FlashcardsOptions>(o =>
            {
                o.ScanBatchSize = 2;
                o.MaxScanPasses = 10;
            })));
        var client = ApiFactory.CreateClientFor(small, NewUid());
        // The seeded topic 2 questions are eligible; the new ones are not, and are more than one batch.
        for (var i = 0; i < 5; i++)
        {
            await AddQuestionAsync(app, content.Topic2.Id, "¿Cuál es incorrecta?", "Una respuesta", $"bad{i}");
        }

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, $"?topicId={content.Topic2.Id}&count=100"));

        deck.Cards.Count.ShouldBe(3);
        deck.ExcludedCount.ShouldBe(5);
    }

    [Fact]
    public async Task ReviewFlashcard_QuestionAnsweredInAQuizToday_GivesNoXpNorGoalProgress()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        var question = content.ActiveQuestionsOf(content.Topic2).First();
        await AnswerInQuizAsync(client, content, question, correct: true);
        var before = (await client.GetFromJsonAsync<LevelResponse>(new Uri("/api/v1/me/level", UriKind.Relative), Ct))!;

        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, true), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct))!;
        body.Xp.Gained.ShouldBe(0);
        body.Xp.TotalXp.ShouldBe(before.TotalXp);
        body.Daily.AnsweredToday.ShouldBe(1);
    }

    [Fact]
    public async Task GetFlashcards_Due_ReturnsOnlyDueQuestionsMostOverdueFirst()
    {
        var (app, time, content, client, _) = await StartAsync();
        await using var host = app;
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        await RateAsync(client, questions[1].Id, knew: false); // due the next day
        time.Advance(TimeSpan.FromDays(1));
        await RateAsync(client, questions[0].Id, knew: false); // due two days after the start
        await RateAsync(client, questions[2].Id, knew: true); // due in two more days
        time.Advance(TimeSpan.FromDays(1));

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?source=Due"));

        deck.Cards.Select(c => c.QuestionId).ShouldBe([questions[1].Id, questions[0].Id]);
    }

    [Fact]
    public async Task GetFlashcards_Bookmarked_ReturnsOnlyOwnBookmarks()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        var other = ApiFactory.CreateClientFor(app, NewUid());
        var questions = content.ActiveQuestionsOf(content.Topic1).ToList();
        (await client.PutAsync(new Uri($"/api/v1/questions/{questions[0].Id}/bookmark", UriKind.Relative), null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await other.PutAsync(new Uri($"/api/v1/questions/{questions[1].Id}/bookmark", UriKind.Relative), null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?source=Bookmarked"));

        deck.Cards.Select(c => c.QuestionId).ShouldBe([questions[0].Id]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetFlashcards_CountOutOfRange_ReturnsBadRequest(int count)
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var response = await client.GetAsync(DeckUri(content.Exam.Id, $"?count={count}"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetFlashcards_UndefinedSource_ReturnsBadRequestOnSource()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var response = await client.GetAsync(DeckUri(content.Exam.Id, "?source=7"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("source");
    }

    [Fact]
    public async Task GetFlashcards_DueWithTopicId_ReturnsOnlyDueQuestionsOfThatTopic()
    {
        var (app, time, content, client, _) = await StartAsync();
        await using var host = app;
        var inTopic = content.ActiveQuestionsOf(content.Topic1).First();
        var otherTopic = content.ActiveQuestionsOf(content.Topic2).First();
        await RateAsync(client, inTopic.Id, knew: false);
        await RateAsync(client, otherTopic.Id, knew: false);
        time.Advance(TimeSpan.FromDays(1));

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, $"?source=Due&topicId={content.Topic1.Id}"));

        deck.Cards.Select(c => c.QuestionId).ShouldBe([inTopic.Id]);
    }

    [Fact]
    public async Task GetFlashcards_Due_DoesNotIncludeAnotherUsersSchedules()
    {
        var (app, time, content, client, _) = await StartAsync();
        await using var host = app;
        var other = ApiFactory.CreateClientFor(app, NewUid());
        await RateAsync(other, content.ActiveQuestionsOf(content.Topic1).First().Id, knew: false);
        time.Advance(TimeSpan.FromDays(1));

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?source=Due"));

        deck.Cards.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetFlashcards_UnknownOrInactiveExam_ReturnsNotFound()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        (await client.GetAsync(DeckUri(Guid.NewGuid()), Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync(DeckUri(content.InactiveExam.Id), Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFlashcards_TopicOfAnotherOrUnknownExam_ReturnsNotFound()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var foreign = await client.GetAsync(DeckUri(content.Exam.Id, $"?topicId={content.OtherExamTopic.Id}"), Ct);
        var unknown = await client.GetAsync(DeckUri(content.Exam.Id, $"?topicId={Guid.NewGuid()}"), Ct);

        await foreign.ShouldBeProblemAsync(HttpStatusCode.NotFound, "topic.not_found");
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFlashcards_EmptyDeck_ReturnsOkWithNoCards()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var deck = await GetDeckAsync(client, DeckUri(content.Exam.Id, "?source=Due"));

        deck.Cards.ShouldBeEmpty();
        deck.ExcludedCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetFlashcards_WithoutToken_ReturnsUnauthorized()
    {
        var (app, _, content, _, _) = await StartAsync();
        await using var host = app;
        using var anonymous = app.CreateClient();

        var response = await anonymous.GetAsync(DeckUri(content.Exam.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- POST review ----

    [Fact]
    public async Task ReviewFlashcard_Knew_SchedulesLikeAnAnswerWithoutConfidenceAndGivesFixedXp()
    {
        var (app, _, content, client, userId) = await StartAsync();
        await using var host = app;
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, true), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct))!;
        body.Xp.Gained.ShouldBe(XpRules.Flashcard);
        body.Xp.Bonus.ShouldBe(0);
        body.Daily.AnsweredToday.ShouldBe(1);

        // Same schedule as a correct answer in a quiz.
        var schedule = (await FindScheduleAsync(app, userId, question.Id))!;
        var quizQuestion = content.ActiveQuestionsOf(content.Topic2).First();
        await AnswerInQuizAsync(client, content, quizQuestion, correct: true);
        var reference = (await FindScheduleAsync(app, userId, quizQuestion.Id))!;
        schedule.DueOn.ShouldBe(reference.DueOn);
        schedule.Stability.ShouldBe(reference.Stability, 1e-9);
        schedule.Difficulty.ShouldBe(reference.Difficulty, 1e-9);
    }

    [Fact]
    public async Task ReviewFlashcard_DidNotKnow_SchedulesLikeAWrongAnswerAndGivesFixedXp()
    {
        var (app, _, content, client, userId) = await StartAsync();
        await using var host = app;
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, false), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct))!;
        body.Xp.Gained.ShouldBe(XpRules.Flashcard);
        body.Daily.AnsweredToday.ShouldBe(1);
        var schedule = (await FindScheduleAsync(app, userId, question.Id))!;
        schedule.DueOn.ShouldBe(Day.AddDays(1));
    }

    [Fact]
    public async Task ReviewFlashcard_MeetingTheDailyGoal_GivesTheBonus()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        const int goal = 5;
        (await client.PutAsJsonAsync(new Uri("/api/v1/me/daily-goal", UriKind.Relative), new UpdateDailyGoalRequest(goal), Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var questions = content.ActiveQuestionsOf(content.Topic1).Concat(content.ActiveQuestionsOf(content.Topic2)).Take(goal).ToList();
        questions.Count.ShouldBe(goal);

        FlashcardReviewResponse? last = null;
        foreach (var question in questions)
        {
            var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, true), Ct);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            last = await response.Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct);
        }

        last.ShouldNotBeNull();
        last.Daily.GoalMetNow.ShouldBeTrue();
        last.Xp.Bonus.ShouldBeGreaterThan(0);
        last.Xp.Gained.ShouldBe(XpRules.Flashcard + last.Xp.Bonus);
    }

    [Fact]
    public async Task ReviewFlashcard_SameCardTwiceOnTheSameDay_SecondGivesNoXpNorGoalProgressButUpdatesTheSchedule()
    {
        var (app, time, content, client, userId) = await StartAsync();
        await using var host = app;
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        var first = (await (await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, true), Ct))
            .Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct))!;
        var scheduleAfterFirst = (await FindScheduleAsync(app, userId, question.Id))!;
        time.Advance(TimeSpan.FromHours(1));

        var secondResponse = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, false), Ct);

        secondResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var second = (await secondResponse.Content.ReadFromJsonAsync<FlashcardReviewResponse>(Ct))!;
        first.Xp.Gained.ShouldBe(XpRules.Flashcard);
        second.Xp.Gained.ShouldBe(0);
        second.Xp.Bonus.ShouldBe(0);
        second.Xp.TotalXp.ShouldBe(first.Xp.TotalXp);
        second.Xp.LeveledUp.ShouldBeFalse();
        second.Daily.AnsweredToday.ShouldBe(first.Daily.AnsweredToday);
        second.Daily.GoalMetNow.ShouldBeFalse();

        var scheduleAfterSecond = (await FindScheduleAsync(app, userId, question.Id))!;
        scheduleAfterSecond.LastAnsweredAt.ShouldBeGreaterThan(scheduleAfterFirst.LastAnsweredAt);
        scheduleAfterSecond.Difficulty.ShouldNotBe(scheduleAfterFirst.Difficulty);
    }

    [Fact]
    public async Task ReviewFlashcard_DidNotKnow_DoesNotCreateAQuizNorAMistake()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        var question = content.ActiveQuestionsOf(content.Topic1).First();

        (await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(question.Id, false), Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var quizzes = await client.GetFromJsonAsync<List<QuizSummaryResponse>>(QuizzesUri, Ct);
        quizzes.ShouldNotBeNull();
        quizzes.ShouldBeEmpty();
        var mistakes = await client.GetFromJsonAsync<MistakeSummaryResponse>(
            new Uri($"/api/v1/exams/{content.Exam.Id}/mistakes", UriKind.Relative), Ct);
        mistakes.ShouldNotBeNull();
        mistakes.Total.ShouldBe(0);
    }

    [Fact]
    public async Task ReviewFlashcard_NotEligibleQuestion_ReturnsBadRequestWithCode()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;
        var questionId = await AddQuestionAsync(app, content.Topic2.Id, "Statement ok?", "Ninguna de las anteriores", "ne");

        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(questionId, true), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "flashcard.not_eligible");
        var problem = await response.Content.ReadAsStringAsync(Ct);
        problem.ShouldContain("Esta pregunta no se puede repasar como tarjeta.");
    }

    [Fact]
    public async Task ReviewFlashcard_UnknownOrInactiveQuestion_ReturnsNotFound()
    {
        var (app, _, content, client, _) = await StartAsync();
        await using var host = app;

        var unknown = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(Guid.NewGuid(), true), Ct);
        var inactive = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(content.InactiveQuestionOf(content.Topic1).Id, true), Ct);

        await unknown.ShouldBeProblemAsync(HttpStatusCode.NotFound, "question.not_found");
        inactive.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReviewFlashcard_EmptyQuestionId_ReturnsBadRequestOnQuestionId()
    {
        var (app, _, _, client, _) = await StartAsync();
        await using var host = app;

        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(Guid.Empty, true), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("questionId");
    }

    [Fact]
    public async Task ReviewFlashcard_WithoutToken_ReturnsUnauthorized()
    {
        var (app, _, content, _, _) = await StartAsync();
        await using var host = app;
        using var anonymous = app.CreateClient();

        var response = await anonymous.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(content.ActiveQuestionsOf(content.Topic1).First().Id, true), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- Helpers ----

    private async Task<(WebApplicationFactory<Program> App, FakeTimeProvider Time, SeededContent Content, HttpClient Client, Guid UserId)> StartAsync()
    {
        var time = new FakeTimeProvider(Start);
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(time);
        }));
        var content = await ContentSeeder.SeedAsync(app.Services);
        var client = ApiFactory.CreateClientFor(app, NewUid());
        var me = await client.GetFromJsonAsync<UserProfileResponse>(MeUri, Ct);
        return (app, time, content, client, me!.Id);
    }

    private static async Task<FlashcardDeckResponse> GetDeckAsync(HttpClient client, Uri uri)
    {
        var response = await client.GetAsync(uri, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<FlashcardDeckResponse>(Ct))!;
    }

    private static async Task<Guid> AddQuestionAsync(WebApplicationFactory<Program> app, Guid topicId, string statement, string answer, string key)
    {
        var question = Question.Create(
            topicId,
            $"flashcards/{Guid.NewGuid():N}/{key}",
            statement,
            "Explanation",
            "CE art. 1",
            [new AnswerOptionData(answer, true), new AnswerOptionData("Other 1", false), new AnswerOptionData("Other 2", false), new AnswerOptionData("Other 3", false)]);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(question);
        await db.SaveChangesAsync(Ct);
        return question.Id;
    }

    private static async Task RateAsync(HttpClient client, Guid questionId, bool knew)
    {
        var response = await client.PostAsJsonAsync(ReviewUri, new FlashcardReviewRequest(questionId, knew), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<ReviewSchedule?> FindScheduleAsync(WebApplicationFactory<Program> app, Guid userId, Guid questionId)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        return await db.ReviewSchedules.AsNoTracking().FirstOrDefaultAsync(r => r.UserId == userId && r.QuestionId == questionId, Ct);
    }

    private static async Task AnswerInQuizAsync(HttpClient client, SeededContent content, Question question, bool correct)
    {
        var created = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3), Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var quiz = (await created.Content.ReadFromJsonAsync<QuizResponse>(Ct))!;
        var optionId = correct ? question.CorrectOption.Id : question.Options.First(o => !o.IsCorrect).Id;
        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/quizzes/{quiz.Id}/answers", UriKind.Relative),
            new SubmitAnswerRequest(question.Id, optionId, null),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}