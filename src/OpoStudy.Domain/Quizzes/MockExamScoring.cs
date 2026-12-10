namespace OpoStudy.Domain.Quizzes;

/// <summary>Scoring of a mock exam: wrong answers subtract a fraction of a correct one and blanks neither add nor subtract.</summary>
public static class MockExamScoring
{
    public static decimal Calculate(int correct, int incorrect, int questionCount, decimal maxScore, decimal penaltyRatio)
    {
        if (questionCount <= 0)
        {
            return 0;
        }

        var net = Math.Max(0m, correct - (incorrect * penaltyRatio));
        return Math.Round(net * maxScore / questionCount, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Points gained (or lost) by answering the unsure questions instead of leaving them blank. They are already counted in correct and incorrect.</summary>
    public static decimal RiskEffect(
        int correct, int incorrect, int unsureCorrect, int unsureIncorrect, int questionCount, decimal maxScore, decimal penaltyRatio) =>
        Calculate(correct, incorrect, questionCount, maxScore, penaltyRatio)
        - Calculate(correct - unsureCorrect, incorrect - unsureIncorrect, questionCount, maxScore, penaltyRatio);
}
