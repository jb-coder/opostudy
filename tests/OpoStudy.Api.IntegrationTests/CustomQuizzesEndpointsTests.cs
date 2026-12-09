using System.Net;
using System.Net.Http.Json;

using OpoStudy.Contracts.Quizzes;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

/// <summary>Custom quizzes (spec 0055): several topics, unseen-only filter and the answered-questions endpoint.</summary>
public sealed class CustomQuizzesEndpointsTests(ApiFactory factory)
{
    private static readonly Uri QuizzesUri = new("/api/v1/quizzes", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri AnsweredUri(Guid examId) => new($"/api/v1/exams/{examId}/answered-questions", UriKind.Relative);

    // ---- Several topics ----

    [Fact]
    public async Task CreateQuiz_WithTwoTopics_CreatesCustomQuizOfThoseTopicsWithoutTopicId()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 100, TopicIds: [content.Topic1.Id, content.Topic2.Id]));

        quiz.Mode.ShouldBe("Custom");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Count.ShouldBe(7);
        quiz.Questions.ShouldAllBe(q => content.Questions[q.QuestionId].IsActive);
    }

    [Fact]
    public async Task CreateQuiz_WithTwoTopics_AsksTheRequestedNumberOfQuestions()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 5, TopicIds: [content.Topic1.Id, content.Topic2.Id, content.Topic2.Id]));

        quiz.Questions.Count.ShouldBe(5);
    }

    [Fact]
    public async Task CreateQuiz_WithOneTopicInTopicIds_BehavesLikeTopicId()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 10, TopicIds: [content.Topic2.Id]));

        quiz.Mode.ShouldBe("ByTopic");
        quiz.TopicId.ShouldBe(content.Topic2.Id);
        quiz.Questions.ShouldAllBe(q => content.Questions[q.QuestionId].TopicId == content.Topic2.Id);
    }

    [Fact]
    public async Task CreateQuiz_WithEmptyTopicIds_IsARandomQuiz()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 10, TopicIds: []));

        quiz.Mode.ShouldBe("Random");
        quiz.TopicId.ShouldBeNull();
    }

    [Fact]
    public async Task CreateQuiz_WithTopicIdAndTopicIds_ReturnsValidationProblem()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            QuizzesUri,
            new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 5, TopicIds: [content.Topic2.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("topicIds");
    }

    [Fact]
    public async Task CreateQuiz_WithEmptyGuidInTopicIds_ReturnsValidationProblem()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 5, TopicIds: [Guid.Empty]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("topicIds");
    }

    [Fact]
    public async Task CreateQuiz_WithTooManyTopicIds_ReturnsValidationProblem()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var ids = Enumerable.Range(0, 201).Select(_ => Guid.NewGuid()).ToList();

        var response = await client.PostAsJsonAsync(QuizzesUri, new CreateQuizRequest(content.Exam.Id, null, 5, TopicIds: ids), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("topicIds");
    }

    [Fact]
    public async Task CreateQuiz_WithATopicOfAnotherExam_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            QuizzesUri,
            new CreateQuizRequest(content.Exam.Id, null, 5, TopicIds: [content.Topic1.Id, content.OtherExamTopic.Id]),
            Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "topic.not_found");
    }

    // ---- Filters ----

    [Theory]
    [InlineData(true, true, false, false, "dueOnly")]
    [InlineData(true, false, true, false, "bookmarkedOnly")]
    [InlineData(false, true, true, false, "bookmarkedOnly")]
    [InlineData(true, false, false, true, "unseenOnly")]
    [InlineData(false, true, false, true, "unseenOnly")]
    [InlineData(false, false, true, true, "unseenOnly")]
    public async Task CreateQuiz_WithTwoFilters_ReturnsValidationProblem(bool mistakes, bool due, bool bookmarked, bool unseen, string key)
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            QuizzesUri,
            new CreateQuizRequest(content.Exam.Id, null, 5, mistakes, due, bookmarked, UnseenOnly: unseen),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain($"\"{key}\"");
    }

    [Fact]
    public async Task CreateQuiz_UnseenOnly_ExcludesWhatTheUserAnsweredButNotWhatAnotherUserAnswered()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var other = factory.CreateClientFor(NewUid());
        using var client = factory.CreateClientFor(NewUid());
        var otherQuiz = await CreateAsync(other, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3));
        await AnswerAllAsync(other, otherQuiz, content);
        var first = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 2));
        await AnswerAllAsync(client, first, content);
        var answeredIds = first.Questions.Select(q => q.QuestionId).ToHashSet();

        var unseen = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 100, UnseenOnly: true));

        unseen.Mode.ShouldBe("Custom");
        unseen.Questions.Count.ShouldBe(7 - 2);
        unseen.Questions.ShouldAllBe(q => !answeredIds.Contains(q.QuestionId));
        unseen.Questions.Count(q => content.Questions[q.QuestionId].TopicId == content.Topic2.Id).ShouldBe(3);
    }

    [Fact]
    public async Task CreateQuiz_UnseenOnlyWithEverythingAnswered_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var all = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3));
        await AnswerAllAsync(client, all, content);

        var response = await client.PostAsJsonAsync(
            QuizzesUri,
            new CreateQuizRequest(content.Exam.Id, null, 5, TopicIds: [content.Topic2.Id], UnseenOnly: true),
            Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_unseen_questions");
    }

    [Fact]
    public async Task CreateQuiz_MistakesOnlyWithTopicIds_LimitsToThoseTopicsAndKeepsReviewMode()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var t1 = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 2));
        await AnswerAllAsync(client, t1, content, correct: false);
        var t2 = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3));
        await AnswerAllAsync(client, t2, content, correct: false);

        var review = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 100, MistakesOnly: true, TopicIds: [content.Topic2.Id]));

        review.Mode.ShouldBe("Review");
        review.TopicId.ShouldBe(content.Topic2.Id);
        review.Questions.Count.ShouldBe(3);
        review.Questions.ShouldAllBe(q => content.Questions[q.QuestionId].TopicId == content.Topic2.Id);
    }

    [Fact]
    public async Task CreateQuiz_BookmarkedOnlyWithTopicIds_LimitsToThoseTopicsAndKeepsBookmarksMode()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var bookmarkedIds = new[] { content.ActiveQuestionsOf(content.Topic1).First().Id, content.ActiveQuestionsOf(content.Topic2).First().Id };
        foreach (var id in bookmarkedIds)
        {
            (await client.PutAsync(new Uri($"/api/v1/questions/{id}/bookmark", UriKind.Relative), null, Ct)).IsSuccessStatusCode.ShouldBeTrue();
        }

        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 10, BookmarkedOnly: true, TopicIds: [content.Topic1.Id, content.Topic2.Id]));
        var limited = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, null, 10, BookmarkedOnly: true, TopicIds: [content.Topic2.Id]));

        quiz.Mode.ShouldBe("Bookmarks");
        quiz.Questions.Count.ShouldBe(2);
        limited.Mode.ShouldBe("Bookmarks");
        limited.Questions.Single().QuestionId.ShouldBe(bookmarkedIds[1]);
    }

    [Fact]
    public async Task CreateQuiz_DueOnlyWithTopicIdsAndNothingDue_Returns422NoDueReviews()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsJsonAsync(
            QuizzesUri,
            new CreateQuizRequest(content.Exam.Id, null, 5, DueOnly: true, TopicIds: [content.Topic1.Id, content.Topic2.Id]),
            Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_due_reviews");
    }

    // ---- Answered questions ----

    [Fact]
    public async Task GetAnsweredQuestions_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(AnsweredUri(Guid.NewGuid()), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAnsweredQuestions_UnknownExam_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(AnsweredUri(Guid.NewGuid()), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task GetAnsweredQuestions_ReturnsOnlyTheCurrentUsersAnswersOfThatExam()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var other = factory.CreateClientFor(NewUid());
        using var client = factory.CreateClientFor(NewUid());
        var otherQuiz = await CreateAsync(other, new CreateQuizRequest(content.Exam.Id, content.Topic2.Id, 3));
        await AnswerAllAsync(other, otherQuiz, content);
        var quiz = await CreateAsync(client, new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 4));
        var answered = quiz.Questions.Take(2).ToList();
        foreach (var question in answered)
        {
            await AnswerAsync(client, quiz, question, content, correct: true);
        }

        var response = await client.GetFromJsonAsync<AnsweredQuestionsResponse>(AnsweredUri(content.Exam.Id), Ct);

        response.ShouldNotBeNull();
        response.QuestionIds.Order().ShouldBe(answered.Select(q => q.QuestionId).Order());
    }

    // ---- Helpers ----

    private static async Task<QuizResponse> CreateAsync(HttpClient client, CreateQuizRequest request)
    {
        var response = await client.PostAsJsonAsync(QuizzesUri, request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return await response.Content.ReadFromJsonAsync<QuizResponse>(Ct) ?? throw new InvalidOperationException("The quiz response was empty.");
    }

    private static async Task AnswerAllAsync(HttpClient client, QuizResponse quiz, SeededContent content, bool correct = true)
    {
        foreach (var question in quiz.Questions)
        {
            await AnswerAsync(client, quiz, question, content, correct);
        }
    }

    private static async Task AnswerAsync(HttpClient client, QuizResponse quiz, QuizQuestionResponse question, SeededContent content, bool correct)
    {
        var seeded = content.Questions[question.QuestionId];
        var option = correct ? seeded.CorrectOption : seeded.Options.First(o => !o.IsCorrect);
        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/quizzes/{quiz.Id}/answers", UriKind.Relative),
            new SubmitAnswerRequest(question.QuestionId, option.Id),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
