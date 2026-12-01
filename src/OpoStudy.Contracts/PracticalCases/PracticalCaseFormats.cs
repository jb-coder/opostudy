namespace OpoStudy.Contracts.PracticalCases;

/// <summary>Values of the <c>Format</c> of a practical case in the API.</summary>
public static class PracticalCaseFormats
{
    /// <summary>Parts with free-text answers, graded by an LLM.</summary>
    public const string Developed = "Developed";

    /// <summary>Common statement and multiple-choice questions, done as a quiz.</summary>
    public const string Test = "Test";
}
