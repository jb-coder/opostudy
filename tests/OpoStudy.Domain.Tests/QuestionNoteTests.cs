using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Domain.Quizzes;

using Shouldly;

namespace OpoStudy.Domain.Tests;

public sealed class QuestionNoteTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid QuestionId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 10, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Create_ValidText_TrimsItAndStoresUtcTime()
    {
        var note = QuestionNote.Create(UserId, QuestionId, "  Remember art. 14  ", Now);

        note.UserId.ShouldBe(UserId);
        note.QuestionId.ShouldBe(QuestionId);
        note.Text.ShouldBe("Remember art. 14");
        note.UpdatedAt.Offset.ShouldBe(TimeSpan.Zero);
        note.UpdatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankText_Throws(string text)
    {
        var ex = Should.Throw<DomainRuleException>(() => QuestionNote.Create(UserId, QuestionId, text, Now));

        ex.Code.ShouldBe("question_note.invalid_text");
    }

    [Fact]
    public void Create_TextOfMaxLength_Succeeds()
    {
        var note = QuestionNote.Create(UserId, QuestionId, new string('a', QuestionNote.MaxTextLength), Now);

        note.Text.Length.ShouldBe(QuestionNote.MaxTextLength);
    }

    [Fact]
    public void Create_TextLongerThanMax_Throws()
    {
        Should.Throw<DomainRuleException>(() => QuestionNote.Create(UserId, QuestionId, new string('a', QuestionNote.MaxTextLength + 1), Now))
            .Code.ShouldBe("question_note.invalid_text");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Create_EmptyId_Throws(bool emptyUser, bool emptyQuestion)
    {
        var ex = Should.Throw<DomainRuleException>(() =>
            QuestionNote.Create(emptyUser ? Guid.Empty : UserId, emptyQuestion ? Guid.Empty : QuestionId, "text", Now));

        ex.Code.ShouldBe("question_note.invalid_id");
    }

    [Fact]
    public void Update_ValidText_ReplacesTextAndTime()
    {
        var note = QuestionNote.Create(UserId, QuestionId, "old", Now);

        note.Update("  new  ", Now.AddMinutes(5));

        note.Text.ShouldBe("new");
        note.UpdatedAt.ShouldBe(Now.AddMinutes(5));
    }

    [Fact]
    public void Update_BlankOrTooLongText_ThrowsAndKeepsTheNote()
    {
        var note = QuestionNote.Create(UserId, QuestionId, "old", Now);

        Should.Throw<DomainRuleException>(() => note.Update(" ", Now.AddMinutes(1)));
        Should.Throw<DomainRuleException>(() => note.Update(new string('a', QuestionNote.MaxTextLength + 1), Now.AddMinutes(1)));

        note.Text.ShouldBe("old");
        note.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Limits_MaxQuestionNotesPerUser_Is2000()
    {
        Limits.MaxQuestionNotesPerUser.ShouldBe(2000);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QuizAttemptCreate_NotesWithOrWithoutTopic_Succeeds(bool withTopic)
    {
        Guid? topicId = withTopic ? Guid.CreateVersion7() : null;

        var attempt = QuizAttempt.Create(UserId, Guid.CreateVersion7(), topicId, QuizMode.Notes, [Guid.CreateVersion7(), Guid.CreateVersion7()], Now);

        attempt.Mode.ShouldBe(QuizMode.Notes);
        attempt.TopicId.ShouldBe(topicId);
        attempt.Answers.Count.ShouldBe(2);
    }
}
