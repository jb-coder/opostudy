using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using OpoStudy.Mobile.Core.MockExams;

namespace OpoStudy.Mobile.Core.ViewModels;

/// <summary>
/// The text of a case (supuesto) shared by several questions, collapsible. It opens the first time one of its questions is shown;
/// after that it stays as the user left it.
/// </summary>
public sealed partial class ExamCaseBlock(string title, string statement) : ObservableObject
{
    private bool _shown;

    public string Title { get; } = title;

    public string Statement { get; } = statement;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial bool IsExpanded { get; set; }

    /// <summary>What a screen reader announces: the title and whether the block is open.</summary>
    public string StateText => OfficialExamTexts.CaseState(Title, IsExpanded);

    /// <summary>Called when a question of the case is shown: opens the block only the first time.</summary>
    public void MarkShown()
    {
        if (_shown)
        {
            return;
        }

        _shown = true;
        IsExpanded = true;
    }

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}

/// <summary>A group of the question index: the questions of one part (official mode) or all of them (mock exam, no title).</summary>
public sealed record MockExamIndexGroup(string? Title, IReadOnlyList<MockExamQuestionItem> Questions)
{
    public bool HasTitle => !string.IsNullOrEmpty(Title);
}

/// <summary>The result of one part of an official exam, with the calculation that gives its score.</summary>
public sealed record OfficialPartResultLine(string Summary, string Calculation, string? MinimumText)
{
    public bool HasMinimumText => !string.IsNullOrEmpty(MinimumText);

    public string AccessibilityText => HasMinimumText ? $"{Summary}. {Calculation}. {MinimumText}" : $"{Summary}. {Calculation}";
}

/// <summary>An official document the exam comes from, opened in the system browser.</summary>
public sealed record ExamSourceLink(string Label, string Url)
{
    public string Description => $"{Label}, se abre en el navegador";
}