using OpoStudy.Domain.Common;

namespace OpoStudy.Domain.StudyPlans;

/// <summary>The day a user sits an exam (one per user and exam). It may end up in the past; it is never removed automatically.</summary>
public sealed class ExamDate
{
    private ExamDate()
    {
    }

    public Guid UserId { get; private set; }
    public Guid ExamId { get; private set; }
    public DateOnly Date { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static ExamDate Create(Guid userId, Guid examId, DateOnly date, DateOnly today, DateTimeOffset now)
    {
        CheckDate(date, today);
        return new ExamDate { UserId = userId, ExamId = examId, Date = date, UpdatedAt = now.ToUniversalTime() };
    }

    public void Reschedule(DateOnly date, DateOnly today, DateTimeOffset now)
    {
        CheckDate(date, today);
        Date = date;
        UpdatedAt = now.ToUniversalTime();
    }

    /// <summary>Whether <paramref name="date"/> lies within [today, today + <see cref="Limits.MaxExamDateDaysAhead"/>].</summary>
    public static bool IsValid(DateOnly date, DateOnly today)
    {
        // DayNumber arithmetic: AddDays would overflow near DateOnly.MaxValue.
        var days = date.DayNumber - today.DayNumber;
        return days >= 0 && days <= Limits.MaxExamDateDaysAhead;
    }

    private static void CheckDate(DateOnly date, DateOnly today)
    {
        if (!IsValid(date, today))
        {
            throw new DomainRuleException("exam_date.invalid", "La fecha del examen debe estar entre hoy y dentro de 3 años.");
        }
    }
}
