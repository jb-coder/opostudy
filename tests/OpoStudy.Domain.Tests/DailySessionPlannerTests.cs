using OpoStudy.Domain.Common;
using OpoStudy.Domain.DailySessions;
using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class DailySessionPlannerTests
{
    private static readonly DateOnly Today = new(2026, 1, 15);

    private static Guid[] Ids(int count) => [.. Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7())];

    private static DailySessionCandidates Candidates(
        IReadOnlyList<DueCandidate>? due = null,
        IReadOnlyList<Guid>? mistakes = null,
        IReadOnlyList<TopicCandidates>? unseen = null,
        IReadOnlyList<TopicCandidates>? practice = null) =>
        new(due ?? [], mistakes ?? [], unseen ?? [], practice ?? []);

    private static DailySessionPlan Compose(int size, DailySessionCandidates candidates, int seed = 1) =>
        DailySessionPlanner.Compose(size, candidates, new Random(seed));

    // ---- Size ----

    [Theory]
    [InlineData(10, null, 10)]
    [InlineData(10, 25, 25)]
    [InlineData(30, 12, 30)]
    [InlineData(10, 0, 10)]
    [InlineData(10, 500, Limits.MaxQuestionsPerQuiz)]
    [InlineData(100, null, 100)]
    public void Size_Combinations_IsTheGreaterOfBothCappedByTheQuizLimit(int dailyGoal, int? suggested, int expected)
    {
        DailySessionPlanner.Size(dailyGoal, suggested).ShouldBe(expected);
    }

    // ---- Compose ----

    [Fact]
    public void Compose_AllCategories_FollowsPriorityDueMistakeUnseenPractice()
    {
        var due = Ids(2);
        var mistakes = Ids(2);
        var unseen = Ids(2);
        var practice = Ids(2);
        var candidates = Candidates(
            [.. due.Select(d => new DueCandidate(d, Today))],
            mistakes,
            [new TopicCandidates(Guid.NewGuid(), unseen)],
            [new TopicCandidates(Guid.NewGuid(), practice)]);

        var plan = Compose(8, candidates);

        plan.Items.Select(i => i.Source).ShouldBe(
        [
            DailySessionSource.Due, DailySessionSource.Due,
            DailySessionSource.Mistake, DailySessionSource.Mistake,
            DailySessionSource.Unseen, DailySessionSource.Unseen,
            DailySessionSource.Practice, DailySessionSource.Practice,
        ]);
        plan.Items.Take(2).Select(i => i.QuestionId).ShouldBe(due, ignoreOrder: true);
        plan.Items.Skip(2).Take(2).Select(i => i.QuestionId).ShouldBe(mistakes, ignoreOrder: true);
        plan.Count(DailySessionSource.Due).ShouldBe(2);
        plan.Count(DailySessionSource.Practice).ShouldBe(2);
    }

    [Fact]
    public void Compose_QuestionDueAndMistake_CountsAsDueOnly()
    {
        var shared = Guid.NewGuid();
        var other = Guid.NewGuid();
        var candidates = Candidates([new DueCandidate(shared, Today)], [shared, other]);

        var plan = Compose(10, candidates);

        plan.Items.Count.ShouldBe(2);
        plan.Items.Single(i => i.QuestionId == shared).Source.ShouldBe(DailySessionSource.Due);
        plan.Items.Single(i => i.QuestionId == other).Source.ShouldBe(DailySessionSource.Mistake);
    }

    [Fact]
    public void Compose_DueQuestions_AreOrderedByDueOnMostOverdueFirst()
    {
        var old = Guid.NewGuid();
        var recent = Guid.NewGuid();
        var today = Guid.NewGuid();
        var candidates = Candidates(
        [
            new DueCandidate(today, Today),
            new DueCandidate(old, Today.AddDays(-9)),
            new DueCandidate(recent, Today.AddDays(-2)),
        ]);

        var plan = Compose(10, candidates);

        plan.Items.Select(i => i.QuestionId).ShouldBe([old, recent, today]);
    }

    [Fact]
    public void Compose_MoreCandidatesThanSize_StopsAtSizeInPriorityOrder()
    {
        var due = Ids(3);
        var candidates = Candidates(
            [.. due.Select(d => new DueCandidate(d, Today))],
            Ids(5),
            [new TopicCandidates(Guid.NewGuid(), Ids(5))]);

        var plan = Compose(4, candidates);

        plan.Items.Count.ShouldBe(4);
        plan.Count(DailySessionSource.Due).ShouldBe(3);
        plan.Count(DailySessionSource.Mistake).ShouldBe(1);
        plan.Items.Select(i => i.QuestionId).Distinct().Count().ShouldBe(4);
    }

    [Fact]
    public void Compose_UnseenInThreeTopics_AlternatesBetweenThem()
    {
        var topics = Enumerable.Range(0, 3).Select(_ => new TopicCandidates(Guid.NewGuid(), Ids(4))).ToList();

        var plan = Compose(6, Candidates(unseen: topics));

        var topicOf = TopicLookup(topics);
        plan.Items.Select(i => topicOf[i.QuestionId]).ShouldBe(
            [topics[0].TopicId, topics[1].TopicId, topics[2].TopicId, topics[0].TopicId, topics[1].TopicId, topics[2].TopicId]);
    }

    [Fact]
    public void Compose_UnseenInFourTopics_FourthEntersOnlyWhenOneRunsOut()
    {
        var topics = new List<TopicCandidates>
        {
            new(Guid.NewGuid(), Ids(1)),
            new(Guid.NewGuid(), Ids(5)),
            new(Guid.NewGuid(), Ids(5)),
            new(Guid.NewGuid(), Ids(5)),
        };

        var plan = Compose(7, Candidates(unseen: topics));

        var topicOf = TopicLookup(topics);
        var sequence = plan.Items.Select(i => topicOf[i.QuestionId]).ToList();

        // Round one: the three weakest topics. The first runs out, so the fourth takes its place afterwards.
        sequence.Take(3).ShouldBe([topics[0].TopicId, topics[1].TopicId, topics[2].TopicId]);
        sequence.Take(3).ShouldNotContain(topics[3].TopicId);
        sequence.Skip(3).ShouldBe([topics[1].TopicId, topics[2].TopicId, topics[3].TopicId, topics[1].TopicId]);
    }

    [Fact]
    public void Compose_PracticeWithEnoughNewQuestions_IsNotUsed()
    {
        var candidates = Candidates(
            unseen: [new TopicCandidates(Guid.NewGuid(), Ids(5))],
            practice: [new TopicCandidates(Guid.NewGuid(), Ids(5))]);

        var plan = Compose(5, candidates);

        plan.Count(DailySessionSource.Unseen).ShouldBe(5);
        plan.Count(DailySessionSource.Practice).ShouldBe(0);
    }

    [Fact]
    public void Compose_NotEnoughNewQuestions_CompletesWithPractice()
    {
        var candidates = Candidates(
            unseen: [new TopicCandidates(Guid.NewGuid(), Ids(2))],
            practice: [new TopicCandidates(Guid.NewGuid(), Ids(5))]);

        var plan = Compose(5, candidates);

        plan.Count(DailySessionSource.Unseen).ShouldBe(2);
        plan.Count(DailySessionSource.Practice).ShouldBe(3);
    }

    [Fact]
    public void Compose_PracticeAlreadyChosenAsDue_IsSkipped()
    {
        var shared = Guid.NewGuid();
        var other = Guid.NewGuid();
        var candidates = Candidates(
            [new DueCandidate(shared, Today)],
            practice: [new TopicCandidates(Guid.NewGuid(), [shared, other])]);

        var plan = Compose(5, candidates);

        plan.Items.Select(i => (i.QuestionId, i.Source)).ShouldBe(
            [(shared, DailySessionSource.Due), (other, DailySessionSource.Practice)]);
    }

    [Fact]
    public void Compose_FewerCandidatesThanSize_ReturnsAllOfThem()
    {
        var plan = Compose(50, Candidates(mistakes: Ids(3), unseen: [new TopicCandidates(Guid.NewGuid(), Ids(2))]));

        plan.Items.Count.ShouldBe(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Compose_NonPositiveSize_ReturnsEmptyPlan(int size)
    {
        var plan = Compose(size, Candidates(mistakes: Ids(3)));

        plan.Items.ShouldBeEmpty();
    }

    [Fact]
    public void Compose_SameSeed_IsDeterministic()
    {
        var candidates = Candidates(mistakes: Ids(10), unseen: [new TopicCandidates(Guid.NewGuid(), Ids(10))]);

        var first = Compose(12, candidates, seed: 7);
        var second = Compose(12, candidates, seed: 7);

        first.Items.ShouldBe(second.Items);
    }

    [Fact]
    public void Compose_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => DailySessionPlanner.Compose(5, null!, new Random(1)));
        Should.Throw<ArgumentNullException>(() => DailySessionPlanner.Compose(5, Candidates(), null!));
    }

    // ---- QuizAttempt ----

    [Fact]
    public void Create_DailySessionWithoutTopic_CreatesTheQuizInOrder()
    {
        var ids = Ids(3);

        var attempt = QuizAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), null, QuizMode.DailySession, ids, DateTimeOffset.UtcNow);

        attempt.Mode.ShouldBe(QuizMode.DailySession);
        attempt.TopicId.ShouldBeNull();
        attempt.Answers.Select(a => a.QuestionId).ShouldBe(ids);
    }

    private static Dictionary<Guid, Guid> TopicLookup(IEnumerable<TopicCandidates> topics) =>
        topics.SelectMany(t => t.QuestionIds.Select(q => (q, t.TopicId))).ToDictionary(x => x.q, x => x.TopicId);
}
