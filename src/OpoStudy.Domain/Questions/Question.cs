using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Questions;

/// <summary>
/// A multiple-choice question with its explanation. It is never deleted, only deactivated, to keep the answer history.
/// </summary>
public sealed class Question
{
    private readonly List<AnswerOption> _options = [];

    private Question()
    {
        Key = Statement = Explanation = LegalReference = string.Empty;
    }

    public Guid Id { get; private set; }

    /// <summary>Topic the question belongs to; <c>null</c> for the questions of a test practical case.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>Practical case the question belongs to; <c>null</c> for the questions of a topic.</summary>
    public Guid? PracticalCaseId { get; private set; }

    /// <summary>Official exam the question belongs to; <c>null</c> for the questions of a topic or a practical case.</summary>
    public Guid? OfficialExamId { get; private set; }

    /// <summary>Stable identifier coming from the versioned content (e.g. <c>malaga-c1/t01/0001</c>).</summary>
    public string Key { get; private set; }

    public string Statement { get; private set; }
    public string Explanation { get; private set; }
    public string LegalReference { get; private set; }

    /// <summary>Optional link to the text of the legal source (BOE or EUR-Lex); <c>null</c> when the question has none.</summary>
    public string? SourceUrl { get; private set; }

    /// <summary>Date the author last checked the question against the consolidated text of its source (from the content).</summary>
    public DateOnly? SourceVerifiedOn { get; private set; }

    /// <summary>Date the source was modified after the question was written; set by the Worker, <c>null</c> when not under review.</summary>
    public DateOnly? SourceChangedOn { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>The options sorted by <see cref="AnswerOption.Order"/>, whatever order the persistence loaded them in.</summary>
    public IReadOnlyList<AnswerOption> Options => [.. _options.OrderBy(o => o.Order)];

    public bool IsPracticalCaseQuestion => PracticalCaseId is not null;

    public bool IsOfficialExamQuestion => OfficialExamId is not null;

    public AnswerOption CorrectOption => _options.Single(o => o.IsCorrect);

    public static Question Create(
        Guid topicId,
        string key,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null)
    {
        return Build(topicId, null, null, key, statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);
    }

    /// <summary>Creates a question of a test practical case (no topic).</summary>
    public static Question CreateForPracticalCase(
        Guid practicalCaseId,
        string key,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null) =>
        Build(null, practicalCaseId, null, key, statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);

    /// <summary>Creates a question of an official exam (no topic, no practical case).</summary>
    public static Question CreateForOfficialExam(
        Guid officialExamId,
        string key,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null) =>
        Build(null, null, officialExamId, key, statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);

    private static Question Build(
        Guid? topicId,
        Guid? practicalCaseId,
        Guid? officialExamId,
        string key,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl,
        DateOnly? sourceVerifiedOn)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        var question = new Question
        {
            Id = Guid.CreateVersion7(),
            TopicId = topicId,
            PracticalCaseId = practicalCaseId,
            OfficialExamId = officialExamId,
            Key = Guard.RequiredText(key, Limits.Key, "question.invalid_key"),
            IsActive = true,
            SourceUrl = SourceUrlPolicy.Normalize(sourceUrl),
            SourceVerifiedOn = sourceVerifiedOn,
        };
        (question.Statement, question.Explanation, question.LegalReference) =
            ValidateTexts(statement, explanation, legalReference);
        for (var order = 0; order < options.Count; order++)
        {
            question._options.Add(AnswerOption.Create(question.Id, order, options[order]));
        }

        return question;
    }

    /// <summary>
    /// Updates the texts and the options (matched by order). The number of options cannot change because
    /// existing answers point to them: in that case create a new question and deactivate this one.
    /// </summary>
    public void Update(
        Guid topicId,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null)
    {
        if (IsPracticalCaseQuestion || IsOfficialExamQuestion)
        {
            throw OwnerKindChanged();
        }

        Apply(statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);
        TopicId = topicId;
    }

    /// <summary>Updates a question of a test practical case; same rules as <see cref="Update"/>.</summary>
    public void UpdateForPracticalCase(
        Guid practicalCaseId,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null)
    {
        if (!IsPracticalCaseQuestion)
        {
            throw OwnerKindChanged();
        }

        Apply(statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);
        PracticalCaseId = practicalCaseId;
    }

    /// <summary>Updates a question of an official exam; same rules as <see cref="Update"/>.</summary>
    public void UpdateForOfficialExam(
        Guid officialExamId,
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl = null,
        DateOnly? sourceVerifiedOn = null)
    {
        if (!IsOfficialExamQuestion)
        {
            throw OwnerKindChanged();
        }

        Apply(statement, explanation, legalReference, options, sourceUrl, sourceVerifiedOn);
        OfficialExamId = officialExamId;
    }

    private static DomainRuleException OwnerKindChanged() => new(
        "question.owner_kind_changed",
        "No se puede mover una pregunta entre un tema, un supuesto y un examen oficial; crea otra con una key nueva y desactiva esta.");

    private void Apply(
        string statement,
        string explanation,
        string legalReference,
        IReadOnlyList<AnswerOptionData> options,
        string? sourceUrl,
        DateOnly? sourceVerifiedOn)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);
        if (options.Count != _options.Count)
        {
            throw new DomainRuleException(
                "question.option_count_changed",
                "No se puede cambiar el número de opciones de una pregunta existente; crea otra y desactiva esta.");
        }

        // Validate everything first so a failure leaves the question untouched.
        var texts = ValidateTexts(statement, explanation, legalReference);
        var optionTexts = options.Select(AnswerOption.ValidateText).ToArray();
        var url = SourceUrlPolicy.Normalize(sourceUrl);

        (Statement, Explanation, LegalReference) = texts;
        SourceUrl = url;
        SourceVerifiedOn = sourceVerifiedOn;
        if (SourceVerifiedOn >= SourceChangedOn)
        {
            SourceChangedOn = null;
        }

        foreach (var option in _options)
        {
            option.Apply(optionTexts[option.Order], options[option.Order].IsCorrect);
        }
    }

    /// <summary>
    /// Flags the question as under review because its source changed on <paramref name="changedOn"/>. Does nothing when the
    /// author already verified the source on or after that date, or when a more recent change is already flagged.
    /// </summary>
    public bool MarkSourceChanged(DateOnly changedOn)
    {
        if (SourceVerifiedOn >= changedOn || SourceChangedOn >= changedOn)
        {
            return false;
        }

        SourceChangedOn = changedOn;
        return true;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static (string Statement, string Explanation, string LegalReference) ValidateTexts(
        string statement,
        string explanation,
        string legalReference) =>
        (Guard.RequiredText(statement, Limits.Statement, "question.invalid_statement"),
         Guard.RequiredText(explanation, Limits.Explanation, "question.invalid_explanation"),
         Guard.RequiredText(legalReference, Limits.LegalReference, "question.invalid_legal_reference"));

    private static void ValidateOptions(IReadOnlyList<AnswerOptionData> options)
    {
        if (options.Count is < Limits.MinOptions or > Limits.MaxOptions)
        {
            throw new DomainRuleException(
                "question.invalid_option_count",
                $"Una pregunta debe tener entre {Limits.MinOptions} y {Limits.MaxOptions} opciones.");
        }

        var correctCount = options.Count(o => o.IsCorrect);
        if (correctCount == 0)
        {
            throw new DomainRuleException("question.no_correct_option", "La pregunta no tiene ninguna opción correcta.");
        }

        if (correctCount > 1)
        {
            throw new DomainRuleException("question.multiple_correct_options", "La pregunta tiene más de una opción correcta.");
        }
    }
}