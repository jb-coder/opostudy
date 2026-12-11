namespace OpoStudy.Mobile.Core.Search;

/// <summary>The search cannot run; the message is for the user.</summary>
public sealed class QuestionSearchException : Exception
{
    public QuestionSearchException(string message)
        : base(message)
    {
    }

    public QuestionSearchException()
        : this(QuestionSearchTexts.NoCopy)
    {
    }

    public QuestionSearchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
