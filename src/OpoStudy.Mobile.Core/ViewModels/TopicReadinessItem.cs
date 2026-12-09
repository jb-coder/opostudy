using OpoStudy.Contracts.StudyPlans;
using OpoStudy.Mobile.Core.StudyPlans;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>A topic of the preparation list in the statistics: coverage bar, seen count and readiness level (always as text).</summary>
public sealed class TopicReadinessItem(TopicReadinessResponse topic)
{
    public TopicReadinessResponse Topic { get; } = topic;

    public string Name => StudyPlanTexts.TopicName(Topic);

    /// <summary>Share of seen questions (0 to 1) for the coverage bar.</summary>
    public double Coverage => Math.Clamp(Topic.CoveragePercent / 100d, 0, 1);

    public string SeenText => StudyPlanTexts.TopicSeen(Topic);

    /// <summary>Readiness name sent by the API (NotStarted, Low, Medium or High); the view colours the label from it.</summary>
    public string Level => Topic.Readiness;

    public string LevelText => StudyPlanTexts.LevelName(Topic.Readiness);

    public string AccessibilityText => $"{Name}. Cobertura {Topic.CoveragePercent} %. {SeenText}. Preparación {LevelText}";
}
