using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Questions;

/// <summary>A personal note a user wrote on a question (a trick, a mnemonic, a doubt). One per user and question.</summary>
public sealed class QuestionNote
{
    public const int MaxTextLength = 1000;

    private QuestionNote()
    {
        Text = string.Empty;
    }

    public Guid UserId { get; private set; }
    public Guid QuestionId { get; private set; }
    public string Text { get; private set; }

    /// <summary>When the user last edited the note (client time, never later than the server's); the latest edit wins.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    public static QuestionNote Create(Guid userId, Guid questionId, string text, DateTimeOffset updatedAt)
    {
        if (userId == Guid.Empty || questionId == Guid.Empty)
        {
            throw new DomainRuleException("question_note.invalid_id", "La nota necesita usuario y pregunta.");
        }

        return new QuestionNote
        {
            UserId = userId,
            QuestionId = questionId,
            Text = Guard.RequiredText(text, MaxTextLength, "question_note.invalid_text"),
            UpdatedAt = updatedAt.ToUniversalTime(),
        };
    }

    public void Update(string text, DateTimeOffset updatedAt)
    {
        Text = Guard.RequiredText(text, MaxTextLength, "question_note.invalid_text");
        UpdatedAt = updatedAt.ToUniversalTime();
    }
}
