using OpoStudy.Domain.Common;
using OpoStudy.Domain.Questions;
using OpoStudy.Mobile.Core.Notes;

using Shouldly;

namespace OpoStudy.Architecture.Tests;

/// <summary>Mobile.Core does not reference Domain, so the limits it copies are checked here.</summary>
public sealed class NoteLimitsTests
{
    [Fact]
    public void MaxLength_MobileCopy_EqualsQuestionNoteMaxTextLength() =>
        QuestionNoteTexts.MaxLength.ShouldBe(QuestionNote.MaxTextLength);

    [Fact]
    public void MaxNotes_MobileCopy_EqualsLimitsMaxQuestionNotesPerUser() =>
        QuestionNoteTexts.MaxNotes.ShouldBe(Limits.MaxQuestionNotesPerUser);

    [Fact]
    public void MaxQuizQuestions_MobileCopy_EqualsLimitsMaxQuestionsPerQuiz() =>
        QuestionNoteTexts.MaxQuizQuestions.ShouldBe(Limits.MaxQuestionsPerQuiz);
}
