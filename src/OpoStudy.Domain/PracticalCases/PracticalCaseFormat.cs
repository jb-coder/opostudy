namespace OpoStudy.Domain.PracticalCases;

/// <summary>How a practical case is done: developed answers graded by an LLM, or multiple-choice questions.</summary>
public enum PracticalCaseFormat
{
    /// <summary>Parts with free-text answers, graded by an LLM.</summary>
    Developed = 0,

    /// <summary>Common statement and multiple-choice questions, graded without an LLM.</summary>
    Test = 1,
}
