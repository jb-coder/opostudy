namespace OpoStudy.Domain.Exams;

/// <summary>Place of a <see cref="Questions.Question"/> in an <see cref="OfficialExam"/>. Only modified through the exam.</summary>
public sealed class OfficialExamQuestion
{
    private OfficialExamQuestion()
    {
    }

    public Guid OfficialExamId { get; private set; }
    public Guid QuestionId { get; private set; }

    /// <summary>Number of the question in the original questionnaire.</summary>
    public int Number { get; private set; }

    public int PartNumber { get; private set; }

    /// <summary>Reserve question: only counts if an ordinary question of its part is annulled.</summary>
    public bool IsReserve { get; private set; }

    /// <summary>Annulled by the selection board: it never counts, whatever the user answers.</summary>
    public bool IsAnnulled { get; private set; }

    public string? CaseCode { get; private set; }

    /// <summary>Warning that the rule behind the question has changed since the exam was held.</summary>
    public string? OutdatedNote { get; private set; }

    internal static OfficialExamQuestion Create(Guid officialExamId, OfficialExamQuestionData data)
    {
        var question = new OfficialExamQuestion { OfficialExamId = officialExamId, QuestionId = data.QuestionId };
        question.Apply(data);
        return question;
    }

    internal bool Matches(OfficialExamQuestionData data) =>
        Number == data.Number
        && PartNumber == data.PartNumber
        && IsReserve == data.IsReserve
        && IsAnnulled == data.IsAnnulled
        && CaseCode == data.CaseCode
        && OutdatedNote == data.OutdatedNote;

    internal void Apply(OfficialExamQuestionData data)
    {
        Number = data.Number;
        PartNumber = data.PartNumber;
        IsReserve = data.IsReserve;
        IsAnnulled = data.IsAnnulled;
        CaseCode = data.CaseCode;
        OutdatedNote = data.OutdatedNote;
    }
}