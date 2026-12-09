using System.Text.RegularExpressions;

using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.Exams;

/// <summary>
/// An exam from a past call (convocatoria) reproduced as it was set: same questions in the same order, time and penalty,
/// with the final answer key (annulled and reserve questions included). It is never deleted, only deactivated, because attempts reference it.
/// </summary>
public sealed partial class OfficialExam
{
    private readonly List<OfficialExamQuestion> _questions = [];
    private readonly List<OfficialExamSource> _sources = [];
    private readonly List<OfficialExamPart> _parts = [];
    private readonly List<OfficialExamCase> _cases = [];

    private OfficialExam()
    {
        Slug = Title = Organization = CallReference = string.Empty;
    }

    public Guid Id { get; private set; }
    public Guid ExamId { get; private set; }
    public string Slug { get; private set; }
    public string Title { get; private set; }
    public string Organization { get; private set; }
    public string CallReference { get; private set; }
    public DateOnly HeldOn { get; private set; }
    public int DurationMinutes { get; private set; }

    /// <summary>Total score needed to pass (on top of the minimum of each part, if it has one).</summary>
    public decimal PassScore { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyList<OfficialExamSource> Sources => _sources;

    public IReadOnlyList<OfficialExamPart> Parts => _parts;

    public IReadOnlyList<OfficialExamCase> Cases => _cases;

    /// <summary>
    /// The questions placed in the exam. Questions that were removed from the content stay here (their <c>Question</c> is deactivated),
    /// so the exam becomes unavailable instead of silently changing.
    /// </summary>
    public IReadOnlyList<OfficialExamQuestion> Questions => _questions;

    /// <summary>Sum of the maximum scores of the parts.</summary>
    public decimal MaxScore => _parts.Sum(p => p.MaxScore);

    /// <summary>The questions in the order of the questionnaire: by part, the ordinary ones first and then the reserve ones, each group by number.</summary>
    public IReadOnlyList<OfficialExamQuestion> OrderedQuestions =>
        [.. _questions.OrderBy(q => q.PartNumber).ThenBy(q => q.IsReserve).ThenBy(q => q.Number)];

    public static OfficialExam Create(
        Guid examId,
        string slug,
        string title,
        string organization,
        string callReference,
        DateOnly heldOn,
        int durationMinutes,
        decimal passScore,
        IReadOnlyList<OfficialExamSource> sources,
        IReadOnlyList<OfficialExamPart> parts,
        IReadOnlyList<OfficialExamCase> cases)
    {
        var exam = new OfficialExam
        {
            Id = Guid.CreateVersion7(),
            ExamId = examId,
            Slug = Guard.Slug(slug, "official_exam.invalid_slug"),
            IsActive = true,
        };
        exam.Update(title, organization, callReference, heldOn, durationMinutes, passScore, sources, parts, cases);
        return exam;
    }

    public void Update(
        string title,
        string organization,
        string callReference,
        DateOnly heldOn,
        int durationMinutes,
        decimal passScore,
        IReadOnlyList<OfficialExamSource> sources,
        IReadOnlyList<OfficialExamPart> parts,
        IReadOnlyList<OfficialExamCase> cases)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(cases);

        // Validate everything first so a failure leaves the entity untouched.
        var validTitle = Guard.RequiredText(title, Limits.Name, "official_exam.invalid_title");
        var validOrganization = Guard.RequiredText(organization, Limits.Name, "official_exam.invalid_organization");
        var validCallReference = Guard.RequiredText(callReference, Limits.CallReference, "official_exam.invalid_call_reference");
        if (durationMinutes is < 1 or > Limits.MaxOfficialExamMinutes)
        {
            throw new DomainRuleException(
                "official_exam.invalid_duration",
                $"La duración debe estar entre 1 y {Limits.MaxOfficialExamMinutes} minutos.");
        }

        var validSources = ValidateSources(sources);
        var validParts = ValidateParts(parts);
        var validCases = ValidateCases(cases);
        var maxScore = validParts.Sum(p => p.MaxScore);
        if (passScore <= 0 || passScore > maxScore || HasMoreThanTwoDecimals(passScore))
        {
            throw new DomainRuleException(
                "official_exam.invalid_pass_score",
                "La nota para aprobar debe ser mayor que 0, tener como mucho dos decimales y no superar la suma de las notas máximas de las partes.");
        }

        Title = validTitle;
        Organization = validOrganization;
        CallReference = validCallReference;
        HeldOn = heldOn;
        DurationMinutes = durationMinutes;
        PassScore = passScore;
        Replace(_sources, validSources);
        Replace(_parts, validParts);
        Replace(_cases, validCases);
    }

    /// <summary>Whether <paramref name="other"/> (e.g. a throwaway built from content) holds the same details: everything but the questions.</summary>
    public bool HasSameDetailsAs(OfficialExam other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Slug == other.Slug
            && Title == other.Title
            && Organization == other.Organization
            && CallReference == other.CallReference
            && HeldOn == other.HeldOn
            && DurationMinutes == other.DurationMinutes
            && PassScore == other.PassScore
            && _sources.SequenceEqual(other._sources)
            && _parts.SequenceEqual(other._parts)
            && _cases.SequenceEqual(other._cases);
    }

    /// <summary>
    /// Places the questions in the exam (adds the new ones and updates the ones that changed, matched by question id).
    /// Placed questions that are not in <paramref name="questions"/> are left as they are. Returns whether anything changed.
    /// </summary>
    public bool SetQuestions(IReadOnlyList<OfficialExamQuestionData> questions)
    {
        ArgumentNullException.ThrowIfNull(questions);

        // Validate everything first so a failure leaves the exam untouched.
        var validQuestions = ValidateQuestions(questions);

        var changed = false;
        foreach (var data in validQuestions)
        {
            var existing = _questions.FirstOrDefault(q => q.QuestionId == data.QuestionId);
            if (existing is null)
            {
                _questions.Add(OfficialExamQuestion.Create(Id, data));
                changed = true;
            }
            else if (!existing.Matches(data))
            {
                existing.Apply(data);
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// The questions that count in <paramref name="partNumber"/>: the ordinary ones that were not annulled plus the first <c>k</c>
    /// non-annulled reserve ones (by number), <c>k</c> being the number of annulled ordinary ones.
    /// </summary>
    public IReadOnlyList<Guid> EvaluableQuestionIds(int partNumber) =>
        [.. SelectEvaluable(_questions.Where(q => q.PartNumber == partNumber)
            .Select(q => new Slot(q.QuestionId, q.Number, q.IsReserve, q.IsAnnulled))).Select(s => s.QuestionId)];

    /// <summary>The questions that count in the whole exam, in the order of the questionnaire.</summary>
    public IReadOnlyList<Guid> EvaluableQuestionIds()
    {
        var evaluable = _parts.SelectMany(p => EvaluableQuestionIds(p.Number)).ToHashSet();
        return [.. OrderedQuestions.Where(q => evaluable.Contains(q.QuestionId)).Select(q => q.QuestionId)];
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static IEnumerable<Slot> SelectEvaluable(IEnumerable<Slot> part)
    {
        var slots = part.ToList();
        var annulledOrdinary = slots.Count(s => !s.IsReserve && s.IsAnnulled);
        return slots.Where(s => !s.IsReserve && !s.IsAnnulled)
            .Concat(slots.Where(s => s.IsReserve && !s.IsAnnulled).OrderBy(s => s.Number).Take(annulledOrdinary))
            .OrderBy(s => s.IsReserve)
            .ThenBy(s => s.Number);
    }

    private static void Replace<T>(List<T> target, IReadOnlyList<T> values)
    {
        // Records compare by value: leaving an equal list untouched avoids a pointless update of the persisted collection.
        if (!target.SequenceEqual(values))
        {
            target.Clear();
            target.AddRange(values);
        }
    }

    private static List<OfficialExamSource> ValidateSources(IReadOnlyList<OfficialExamSource> sources)
    {
        if (sources.Count is < 1 or > Limits.MaxOfficialExamSources)
        {
            throw new DomainRuleException(
                "official_exam.invalid_sources",
                $"Un examen oficial debe tener entre 1 y {Limits.MaxOfficialExamSources} fuentes.");
        }

        var valid = new List<OfficialExamSource>();
        foreach (var source in sources)
        {
            var label = Guard.RequiredText(source?.Label, Limits.SourceLabel, "official_exam.invalid_sources");
            var url = Guard.RequiredText(source?.Url, Limits.SourceUrl, "official_exam.invalid_sources");
            if (!url.StartsWith("https://", StringComparison.Ordinal) || !Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_sources",
                    $"La URL de la fuente '{label}' debe ser una dirección https válida.");
            }

            valid.Add(new OfficialExamSource(label, url));
        }

        return valid;
    }

    private static List<OfficialExamPart> ValidateParts(IReadOnlyList<OfficialExamPart> parts)
    {
        if (parts.Count is < 1 or > Limits.MaxOfficialExamParts)
        {
            throw new DomainRuleException(
                "official_exam.invalid_parts",
                $"Un examen oficial debe tener entre 1 y {Limits.MaxOfficialExamParts} partes.");
        }

        var valid = new List<OfficialExamPart>();
        foreach (var part in parts)
        {
            ArgumentNullException.ThrowIfNull(part);
            var title = Guard.RequiredText(part.Title, Limits.PartTitle, "official_exam.invalid_parts");
            if (part.Number < 1 || valid.Any(p => p.Number == part.Number))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_parts",
                    $"El número de parte {part.Number} no es válido o está repetido.");
            }

            if (part.OrdinaryCount is < 1 or > Limits.MaxOfficialExamPartQuestions)
            {
                throw new DomainRuleException(
                    "official_exam.invalid_parts",
                    $"La parte {part.Number} debe tener entre 1 y {Limits.MaxOfficialExamPartQuestions} preguntas ordinarias.");
            }

            if (part.MaxScore <= 0 || part.MaxScore > Limits.MaxOfficialExamPartScore || HasMoreThanTwoDecimals(part.MaxScore))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_parts",
                    $"La nota máxima de la parte {part.Number} debe ser mayor que 0, como mucho {Limits.MaxOfficialExamPartScore} y con dos decimales como máximo.");
            }

            if (part.PassScore is { } passScore && (passScore <= 0 || passScore > part.MaxScore || HasMoreThanTwoDecimals(passScore)))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_parts",
                    $"La nota mínima de la parte {part.Number} debe estar entre 0 y su nota máxima.");
            }

            if (part.PenaltyDivisor is < 0 or > Limits.MaxOfficialExamPenaltyDivisor)
            {
                throw new DomainRuleException(
                    "official_exam.invalid_parts",
                    $"El divisor de penalización de la parte {part.Number} debe estar entre 0 y {Limits.MaxOfficialExamPenaltyDivisor}.");
            }

            valid.Add(part with { Title = title });
        }

        return valid;
    }

    private static List<OfficialExamCase> ValidateCases(IReadOnlyList<OfficialExamCase> cases)
    {
        var valid = new List<OfficialExamCase>();
        foreach (var item in cases)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.Code is null || !CaseCodeRegex().IsMatch(item.Code))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_cases",
                    $"El código de supuesto '{item.Code}' no es válido: de 1 a {Limits.CaseCode} letras mayúsculas o números.");
            }

            if (valid.Any(c => c.Code == item.Code))
            {
                throw new DomainRuleException("official_exam.invalid_cases", $"El código de supuesto '{item.Code}' está repetido.");
            }

            valid.Add(new OfficialExamCase(
                item.Code,
                Guard.RequiredText(item.Title, Limits.PartTitle, "official_exam.invalid_cases"),
                Guard.RequiredText(item.Statement, Limits.CaseStatement, "official_exam.invalid_cases")));
        }

        return valid;
    }

    private List<OfficialExamQuestionData> ValidateQuestions(IReadOnlyList<OfficialExamQuestionData> questions)
    {
        if (questions.Count is < 1 or > Limits.MaxOfficialExamQuestions)
        {
            throw new DomainRuleException(
                "official_exam.invalid_questions",
                $"Un examen oficial debe tener entre 1 y {Limits.MaxOfficialExamQuestions} preguntas.");
        }

        var valid = new List<OfficialExamQuestionData>();
        foreach (var data in questions)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.Number is < 1 or > Limits.MaxOfficialExamQuestionNumber)
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"El número de pregunta {data.Number} debe estar entre 1 y {Limits.MaxOfficialExamQuestionNumber}.");
            }

            if (valid.Any(q => q.Number == data.Number || q.QuestionId == data.QuestionId)
                || _questions.Any(q => q.Number == data.Number && q.QuestionId != data.QuestionId))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"El número de pregunta {data.Number} está repetido.");
            }

            if (_parts.All(p => p.Number != data.PartNumber))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"La pregunta {data.Number} pertenece a la parte {data.PartNumber}, que no existe.");
            }

            if (data.CaseCode is not null && _cases.All(c => c.Code != data.CaseCode))
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"La pregunta {data.Number} pertenece al supuesto '{data.CaseCode}', que no existe.");
            }

            valid.Add(data with { OutdatedNote = Guard.OptionalText(data.OutdatedNote, Limits.OutdatedNote, "official_exam.invalid_questions") });
        }

        foreach (var part in _parts)
        {
            var inPart = valid.Where(q => q.PartNumber == part.Number).ToList();
            var ordinary = inPart.Count(q => !q.IsReserve);
            if (ordinary != part.OrdinaryCount)
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"La parte {part.Number} tiene {ordinary} preguntas ordinarias y debería tener {part.OrdinaryCount}.");
            }

            if (!SelectEvaluable(inPart.Select(q => new Slot(q.QuestionId, q.Number, q.IsReserve, q.IsAnnulled))).Any())
            {
                throw new DomainRuleException(
                    "official_exam.invalid_questions",
                    $"La parte {part.Number} no tiene ninguna pregunta evaluable.");
            }
        }

        return valid;
    }

    private static bool HasMoreThanTwoDecimals(decimal value) => decimal.Round(value, 2) != value;

    [GeneratedRegex("^[A-Z0-9]{1,5}$", RegexOptions.CultureInvariant)]
    private static partial Regex CaseCodeRegex();

    private sealed record Slot(Guid QuestionId, int Number, bool IsReserve, bool IsAnnulled);
}
