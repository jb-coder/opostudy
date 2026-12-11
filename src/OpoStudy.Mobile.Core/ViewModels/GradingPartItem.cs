using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using OpoStudy.Contracts.Gradings;
using OpoStudy.Mobile.Core.PracticalCases;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// The difference of a score against the previous grading. It is text plus an icon (chosen by the view), never only colour.
/// </summary>
/// <param name="Text">Signed amount (<c>+1</c>, <c>−0,5</c>, <c>=</c>).</param>
/// <param name="Description">What the screen reader says (<c>sube 1 punto</c>).</param>
/// <param name="Sign">1, -1 or 0.</param>
public sealed record ScoreChange(string Text, string Description, int Sign)
{
    public bool IsUp => Sign > 0;

    public bool IsDown => Sign < 0;

    public bool IsSame => Sign == 0;

    /// <summary><c>null</c> when there is nothing to compare with.</summary>
    public static ScoreChange? From(decimal now, decimal? before) =>
        before is { } previous
            ? new ScoreChange(
                now == previous ? PracticalCaseTexts.Same : PracticalCaseTexts.SignedPoints(now - previous),
                PracticalCaseTexts.DifferenceDescription(now - previous),
                Math.Sign(now - previous))
            : null;
}

/// <summary>A criterion of the rubric with the points awarded. The mark is text plus icon (chosen by the view), never only colour.</summary>
public sealed record CriterionItem(string Description, string PointsText, string MarkText, bool IsComplete, bool IsNone, ScoreChange? Change = null)
{
    public bool IsPartial => !IsComplete && !IsNone;

    public bool HasChange => Change is not null;

    public static CriterionItem From(CriterionScoreResponse criterion)
    {
        ArgumentNullException.ThrowIfNull(criterion);

        var complete = criterion.Awarded == criterion.Points;
        var none = !complete && criterion.Awarded == 0;
        var text = complete
            ? PracticalCaseTexts.CriterionComplete
            : none ? PracticalCaseTexts.CriterionNone : PracticalCaseTexts.CriterionPartial;
        return new CriterionItem(
            criterion.Description,
            PracticalCaseTexts.Ratio(criterion.Awarded, criterion.Points),
            text,
            complete,
            none,
            ScoreChange.From(criterion.Awarded, criterion.PreviousAwarded));
    }
}

/// <summary>A collapsible block of text of a part (statement, the user's answer or the model answer). Collapsed by default.</summary>
public sealed partial class GradingBlock(string title, string content) : ObservableObject
{
    public string Title { get; } = title;

    public string Content { get; } = content;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial bool IsExpanded { get; set; }

    /// <summary>What a screen reader announces: the title and whether the block is open.</summary>
    public string StateText => $"{Title}, {(IsExpanded ? "desplegado" : "plegado")}";

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}

/// <summary>One part of a completed grading: score, comments, criteria and the collapsible blocks.</summary>
public sealed class GradingPartItem
{
    public GradingPartItem(GradingAnswerResponse answer)
    {
        ArgumentNullException.ThrowIfNull(answer);

        Order = answer.Order;
        Title = PracticalCaseTexts.PartResult(answer.Order, answer.Score, answer.MaxPoints);
        Change = ScoreChange.From(answer.Score ?? 0, answer.PreviousScore);
        Feedback = string.IsNullOrWhiteSpace(answer.Feedback) ? null : answer.Feedback;
        Criteria = [.. (answer.Criteria ?? []).Select(CriterionItem.From)];
        Statement = new GradingBlock(PracticalCaseTexts.StatementBlock, answer.Statement);
        Answer = new GradingBlock(
            PracticalCaseTexts.AnswerBlock,
            string.IsNullOrWhiteSpace(answer.Text) ? PracticalCaseTexts.BlankAnswer : answer.Text);
        Model = answer.ModelAnswer is null ? null : new GradingBlock(PracticalCaseTexts.ModelAnswerBlock, answer.ModelAnswer);
        Blocks = [.. new[] { Statement, Answer, Model }.OfType<GradingBlock>()];
    }

    public int Order { get; }

    public string Title { get; }

    /// <summary>Difference of the score of the part against the previous grading; <c>null</c> when it cannot be compared.</summary>
    public ScoreChange? Change { get; }

    public bool HasChange => Change is not null;

    public string? Feedback { get; }

    public bool HasFeedback => Feedback is not null;

    public IReadOnlyList<CriterionItem> Criteria { get; }

    public bool HasCriteria => Criteria.Count > 0;

    public GradingBlock Statement { get; }

    public GradingBlock Answer { get; }

    /// <summary><c>null</c> when the server did not send a model answer (it hides the block).</summary>
    public GradingBlock? Model { get; }

    public bool HasModel => Model is not null;

    /// <summary>The blocks to show, in order; the model answer is left out when there is none.</summary>
    public IReadOnlyList<GradingBlock> Blocks { get; }
}