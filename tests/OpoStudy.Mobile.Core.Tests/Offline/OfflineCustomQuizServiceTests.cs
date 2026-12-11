using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class OfflineCustomQuizServiceTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;

    private readonly TempDatabase _temp = new();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
    private readonly LocalQuizStore _store;
    private readonly KnownMistakeStore _known;
    private readonly OfflineContentStore _content;

    public OfflineCustomQuizServiceTests()
    {
        _auth.UserId.Returns("user-a");
        _store = new LocalQuizStore(_temp.Database);
        _known = new KnownMistakeStore(_temp.Database);
        var api = Substitute.For<IOpoStudyApi>();
        api.GetOfflineContentAsync(ExamId, Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(OfflineTestData.ContentResponse(HttpStatusCode.OK, OfflineTestData.Content(topics: 3, questionsPerTopic: 3)));
        _content = new OfflineContentStore(api, _temp.Database, _time, NullLogger<OfflineContentStore>.Instance);
        _content.RefreshAsync(ExamId, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private OfflineQuizService CreateSut() => new(_store, _known, new DailySessionStore(_temp.Database), Substitute.For<ISavedQuizSetupStore>(), _content, _auth, _time, NullLogger<OfflineQuizService>.Instance, new Random(1));

    private static Guid[] Topics(params int[] numbers) => [.. numbers.Select(OfflineTestData.TopicId)];

    [Fact]
    public async Task CreateCustomAsync_AllWithSeveralTopics_UsesOnlyQuestionsOfThoseTopics()
    {
        var sut = CreateSut();

        var quiz = await sut.CreateCustomAsync(ExamId, Topics(1, 3), 50, CustomQuizFilter.All, Ct);

        quiz.Mode.ShouldBe("Custom");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Count.ShouldBe(6);
        quiz.Questions.ShouldAllBe(q => q.QuestionId != Guid.Empty
            && (Enumerable.Range(1, 3).Any(i => q.QuestionId == OfflineTestData.QuestionId(1, i))
                || Enumerable.Range(1, 3).Any(i => q.QuestionId == OfflineTestData.QuestionId(3, i))));
    }

    [Fact]
    public async Task CreateCustomAsync_AllWithOneTopic_IsByTopicWithThatTopic()
    {
        var quiz = await CreateSut().CreateCustomAsync(ExamId, Topics(2), 10, CustomQuizFilter.All, Ct);

        quiz.Mode.ShouldBe("ByTopic");
        quiz.TopicId.ShouldBe(OfflineTestData.TopicId(2));
        quiz.Questions.Count.ShouldBe(3);
    }

    [Fact]
    public async Task CreateCustomAsync_AllWithoutTopics_IsRandomOverTheWholeExam()
    {
        var quiz = await CreateSut().CreateCustomAsync(ExamId, null, 4, CustomQuizFilter.All, Ct);

        quiz.Mode.ShouldBe("Random");
        quiz.TopicId.ShouldBeNull();
        quiz.Questions.Count.ShouldBe(4);
    }

    [Fact]
    public async Task CreateCustomAsync_UnseenWithoutCopy_Throws()
    {
        var act = () => CreateSut().CreateCustomAsync(ExamId, null, 10, CustomQuizFilter.Unseen, Ct);

        var ex = await Should.ThrowAsync<OfflineQuizException>(act);
        ex.Message.ShouldBe("Para elegir solo preguntas no vistas sin conexión, abre antes esta pantalla con conexión.");
    }

    [Fact]
    public async Task CreateCustomAsync_Unseen_ExcludesTheServerCopyAndLocalAnswers()
    {
        var sut = CreateSut();
        await sut.SaveAnsweredAsync(ExamId, new AnsweredQuestionsResponse([OfflineTestData.QuestionId(1, 1), OfflineTestData.QuestionId(1, 2)]), Ct);
        var local = await sut.CreateCustomAsync(ExamId, Topics(1), 10, CustomQuizFilter.All, Ct);
        await sut.AnswerAsync(local.Id, OfflineTestData.QuestionId(1, 3), OfflineTestData.CorrectOptionId(1, 3), null, null, Ct);

        var act = () => sut.CreateCustomAsync(ExamId, Topics(1), 10, CustomQuizFilter.Unseen, Ct);

        var ex = await Should.ThrowAsync<OfflineQuizException>(act);
        ex.Message.ShouldBe("Ya has respondido todas las preguntas de los temas elegidos.");
        var other = await sut.CreateCustomAsync(ExamId, Topics(1, 2), 50, CustomQuizFilter.Unseen, Ct);
        other.Mode.ShouldBe("Custom");
        other.Questions.Count.ShouldBe(3);
        other.Questions.ShouldAllBe(q => q.QuestionId == OfflineTestData.QuestionId(2, 1) || q.QuestionId == OfflineTestData.QuestionId(2, 2) || q.QuestionId == OfflineTestData.QuestionId(2, 3));
    }

    [Fact]
    public async Task RecordAnswerAsync_AddsTheQuestionToTheAnsweredCopy()
    {
        var sut = CreateSut();
        await sut.SaveAnsweredAsync(ExamId, new AnsweredQuestionsResponse([]), Ct);

        await sut.RecordAnswerAsync(ExamId, OfflineTestData.QuestionId(1, 1), true, Ct);

        var quiz = await sut.CreateCustomAsync(ExamId, Topics(1), 10, CustomQuizFilter.Unseen, Ct);
        quiz.Questions.Select(q => q.QuestionId).ShouldNotContain(OfflineTestData.QuestionId(1, 1));
        quiz.Questions.Count.ShouldBe(2);
    }

    [Fact]
    public async Task CreateCustomAsync_Mistakes_IsAReviewLimitedToTheTopics()
    {
        var sut = CreateSut();
        await sut.SaveMistakesAsync(
            ExamId,
            new MistakeSummaryResponse(
                2,
                [
                    new TopicMistakeCountResponse(OfflineTestData.TopicId(1), 1, [OfflineTestData.QuestionId(1, 1)]),
                    new TopicMistakeCountResponse(OfflineTestData.TopicId(2), 1, [OfflineTestData.QuestionId(2, 1)]),
                ]),
            Ct);

        var quiz = await sut.CreateCustomAsync(ExamId, Topics(2), 10, CustomQuizFilter.Mistakes, Ct);

        quiz.Mode.ShouldBe("Review");
        quiz.TopicId.ShouldBe(OfflineTestData.TopicId(2));
        quiz.Questions.Single().QuestionId.ShouldBe(OfflineTestData.QuestionId(2, 1));
    }

    [Fact]
    public async Task DeleteUserDataAsync_AlsoDeletesTheAnsweredCopy()
    {
        var sut = CreateSut();
        await sut.SaveAnsweredAsync(ExamId, new AnsweredQuestionsResponse([OfflineTestData.QuestionId(1, 1)]), Ct);

        await sut.DeleteUserDataAsync("user-a", Ct);

        (await _known.GetAnsweredAsync("user-a", ExamId, Ct)).ShouldBeNull();
    }
}
