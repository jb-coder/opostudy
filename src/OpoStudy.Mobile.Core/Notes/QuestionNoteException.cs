namespace OpoStudy.Mobile.Core.Notes;

/// <summary>A note cannot be saved. <see cref="Exception.Message"/> is a user-facing (Spanish) text.</summary>
public sealed class QuestionNoteException : Exception
{
    public QuestionNoteException(string message)
        : base(message)
    {
    }

    public QuestionNoteException()
        : this(QuestionNoteTexts.LimitReached)
    {
    }

    public QuestionNoteException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
