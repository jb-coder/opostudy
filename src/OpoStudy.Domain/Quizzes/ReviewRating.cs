namespace OpoStudy.Domain.Quizzes;

/// <summary>How well a question was remembered when it was reviewed. The numeric values are used by the FSRS formulas.</summary>
public enum ReviewRating
{
    Again = 1,
    Hard = 2,
    Good = 3,
    Easy = 4,
}

public static class ReviewRatings
{
    /// <summary>
    /// Rating of an answer: wrong is <see cref="ReviewRating.Again"/>; right with <see cref="AnswerConfidence.Unsure"/> is
    /// <see cref="ReviewRating.Hard"/>; any other right answer is <see cref="ReviewRating.Good"/>.
    /// <see cref="ReviewRating.Easy"/> is not derived from answers yet.
    /// </summary>
    public static ReviewRating From(bool isCorrect, AnswerConfidence? confidence) =>
        !isCorrect ? ReviewRating.Again
        : confidence == AnswerConfidence.Unsure ? ReviewRating.Hard
        : ReviewRating.Good;
}
