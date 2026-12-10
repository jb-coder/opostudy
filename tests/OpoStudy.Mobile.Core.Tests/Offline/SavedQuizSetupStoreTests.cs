using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using OpoStudy.Mobile.Core.Auth;
using OpoStudy.Mobile.Core.Offline;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Offline;

public sealed class SavedQuizSetupStoreTests : IDisposable
{
    private static readonly Guid ExamId = OfflineTestData.ExamId;
    private static readonly Guid OtherExamId = Guid.Parse("11111111-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TempDatabase _temp = new();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly SavedQuizSetupStore _sut;

    public SavedQuizSetupStoreTests()
    {
        _auth.UserId.Returns("user-a");
        _sut = new SavedQuizSetupStore(_temp.Database, _auth, _time, NullLogger<SavedQuizSetupStore>.Instance);
    }

    public void Dispose() => _temp.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SavedQuizSetup Setup(string name, Guid? examId = null, IReadOnlyList<Guid>? topics = null) =>
        new(Guid.NewGuid(), examId ?? ExamId, name, topics, CustomQuizFilterChoice.Unseen, 20, Now, null);

    [Fact]
    public async Task AddAsync_ThenListAsync_ReturnsTheSetupWithAllItsValues()
    {
        var topics = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var setup = Setup("Bloque II", topics: topics);

        await _sut.AddAsync(setup, Ct);

        var listed = (await _sut.ListAsync(ExamId, Ct)).ShouldHaveSingleItem();
        listed.Id.ShouldBe(setup.Id);
        listed.Name.ShouldBe("Bloque II");
        listed.TopicIds.ShouldBe(topics);
        listed.Filter.ShouldBe(CustomQuizFilterChoice.Unseen);
        listed.QuestionCount.ShouldBe(20);
        listed.CreatedAt.ShouldBe(Now);
        listed.LastUsedAt.ShouldBeNull();
    }

    [Fact]
    public async Task AddAsync_NullTopicIds_ListsNullTopicIds()
    {
        await _sut.AddAsync(Setup("Todo"), Ct);

        (await _sut.ListAsync(ExamId, Ct)).Single().TopicIds.ShouldBeNull();
    }

    [Fact]
    public async Task ListAsync_UsedAndNeverUsed_OrdersByLastUsedDescendingThenByName()
    {
        var a = Setup("A");
        var b = Setup("B");
        var c = Setup("C");
        var d = Setup("D");
        foreach (var s in new[] { d, c, b, a })
        {
            await _sut.AddAsync(s, Ct);
        }

        await _sut.MarkUsedAsync(b.Id, Ct);
        _time.Advance(TimeSpan.FromHours(1));
        await _sut.MarkUsedAsync(c.Id, Ct);

        (await _sut.ListAsync(ExamId, Ct)).Select(s => s.Name).ShouldBe(["C", "B", "A", "D"]);
    }

    [Fact]
    public async Task RenameAsync_NewName_ChangesTheName()
    {
        var setup = Setup("Antes");
        await _sut.AddAsync(setup, Ct);

        await _sut.RenameAsync(setup.Id, "  Después ", Ct);

        (await _sut.ListAsync(ExamId, Ct)).Single().Name.ShouldBe("Después");
    }

    [Fact]
    public async Task RenameAsync_ToItsOwnNameWithOtherCase_IsAllowed()
    {
        var setup = Setup("Antes");
        await _sut.AddAsync(setup, Ct);

        await _sut.RenameAsync(setup.Id, "ANTES", Ct);

        (await _sut.ListAsync(ExamId, Ct)).Single().Name.ShouldBe("ANTES");
    }

    [Fact]
    public async Task RenameAsync_NameOfAnotherSetup_Throws()
    {
        await _sut.AddAsync(Setup("Uno"), Ct);
        var two = Setup("Dos");
        await _sut.AddAsync(two, Ct);

        var ex = await Should.ThrowAsync<SavedQuizSetupException>(() => _sut.RenameAsync(two.Id, "uno", Ct));

        ex.Message.ShouldBe(SavedQuizSetupException.DuplicateName);
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyThatSetup()
    {
        var keep = Setup("Se queda");
        var gone = Setup("Se va");
        await _sut.AddAsync(keep, Ct);
        await _sut.AddAsync(gone, Ct);

        await _sut.DeleteAsync(gone.Id, Ct);

        (await _sut.ListAsync(ExamId, Ct)).Select(s => s.Id).ShouldBe([keep.Id]);
    }

    [Fact]
    public async Task MarkUsedAsync_SetsLastUsedAtToNow()
    {
        var setup = Setup("Uno");
        await _sut.AddAsync(setup, Ct);
        _time.Advance(TimeSpan.FromMinutes(5));

        await _sut.MarkUsedAsync(setup.Id, Ct);

        (await _sut.ListAsync(ExamId, Ct)).Single().LastUsedAt.ShouldBe(Now.AddMinutes(5));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123456789012345678901234567890X")]
    public async Task AddAsync_InvalidName_Throws(string name)
    {
        var ex = await Should.ThrowAsync<SavedQuizSetupException>(() => _sut.AddAsync(Setup(name), Ct));

        ex.Message.ShouldBe(SavedQuizSetupException.InvalidName);
    }

    [Fact]
    public async Task AddAsync_NameOfFortyCharactersWithSpaces_IsTrimmedAndAccepted()
    {
        var name = new string('a', 40);

        await _sut.AddAsync(Setup($"  {name}  "), Ct);

        (await _sut.ListAsync(ExamId, Ct)).Single().Name.ShouldBe(name);
    }

    [Fact]
    public async Task AddAsync_RepeatedNameIgnoringCase_Throws()
    {
        await _sut.AddAsync(Setup("Bloque I"), Ct);

        var ex = await Should.ThrowAsync<SavedQuizSetupException>(() => _sut.AddAsync(Setup(" bloque i "), Ct));

        ex.Message.ShouldBe(SavedQuizSetupException.DuplicateName);
    }

    [Fact]
    public async Task AddAsync_SameNameInAnotherExamOrUser_IsAllowed()
    {
        await _sut.AddAsync(Setup("Igual"), Ct);
        await _sut.AddAsync(Setup("Igual", OtherExamId), Ct);
        _auth.UserId.Returns("user-b");

        await _sut.AddAsync(Setup("Igual"), Ct);

        (await _sut.ListAsync(ExamId, Ct)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task AddAsync_TwentyFirstSetup_Throws()
    {
        for (var i = 1; i <= 20; i++)
        {
            await _sut.AddAsync(Setup($"Config {i}"), Ct);
        }

        var ex = await Should.ThrowAsync<SavedQuizSetupException>(() => _sut.AddAsync(Setup("Config 21"), Ct));

        ex.Message.ShouldBe(SavedQuizSetupException.TooMany);
        await _sut.AddAsync(Setup("Otra oposición", OtherExamId), Ct);
    }

    [Fact]
    public async Task ListAsync_OtherUser_DoesNotSeeTheSetups()
    {
        await _sut.AddAsync(Setup("Mía"), Ct);
        _auth.UserId.Returns("user-b");

        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ListAsync_OtherExam_DoesNotSeeTheSetups()
    {
        await _sut.AddAsync(Setup("Mía"), Ct);

        (await _sut.ListAsync(OtherExamId, Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ListAsync_WithoutSession_ReturnsEmpty()
    {
        await _sut.AddAsync(Setup("Mía"), Ct);
        _auth.UserId.Returns((string?)null);

        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ListAsync_UnreadableRows_AreSkippedWithoutBreakingTheList()
    {
        await _sut.AddAsync(Setup("Buena"), Ct);
        await InsertRawAsync("not json", "Unseen");
        await InsertRawAsync(null, "NoSuchFilter");

        (await _sut.ListAsync(ExamId, Ct)).Select(s => s.Name).ShouldBe(["Buena"]);
    }

    [Fact]
    public async Task DeleteUserDataAsync_RemovesOnlyThatUsersSetups()
    {
        await _sut.AddAsync(Setup("De A"), Ct);
        _auth.UserId.Returns("user-b");
        await _sut.AddAsync(Setup("De B"), Ct);

        await _sut.DeleteUserDataAsync("user-a", Ct);

        (await _sut.ListAsync(ExamId, Ct)).Select(s => s.Name).ShouldBe(["De B"]);
        _auth.UserId.Returns("user-a");
        (await _sut.ListAsync(ExamId, Ct)).ShouldBeEmpty();
    }

    private async Task InsertRawAsync(string? topicIds, string filter)
    {
        await using var connection = await _temp.Database.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO saved_quiz_setups (id, user_id, exam_id, name, topic_ids, filter, question_count, created_at)
            VALUES ($id, 'user-a', $examId, $name, $topicIds, $filter, 10, $createdAt)
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
        command.Parameters.AddWithValue("$examId", ExamId.ToString("D"));
        command.Parameters.AddWithValue("$name", "Rota " + Guid.NewGuid());
        command.Parameters.AddWithValue("$topicIds", (object?)topicIds ?? DBNull.Value);
        command.Parameters.AddWithValue("$filter", filter);
        command.Parameters.AddWithValue("$createdAt", Now.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync(Ct);
    }
}