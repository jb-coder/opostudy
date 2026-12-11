using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.Exams;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Infrastructure.Content;

/// <summary>
/// Idempotent upsert of the content into the database, in a single transaction (spec 0003).
/// Questions that disappear from the content are deactivated, never deleted.
/// Known limitation: topic numbers that collide with the unique index (exam_id, number) during one import fail (see spec 0003).
/// </summary>
public sealed class ContentImporter(OpoStudyDbContext db)
{
    public async Task<ImportReport> ImportAsync(IReadOnlyList<ExamContent> exams, bool dryRun, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exams);

        // Aspire enables connection retries, so the whole unit of work runs inside the execution strategy.
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                try
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(token);
                    var report = await ApplyAsync(exams, dryRun, token);
                    if (dryRun)
                    {
                        await transaction.RollbackAsync(token);
                    }
                    else
                    {
                        await transaction.CommitAsync(token);
                    }

                    return report;
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            },
            ct);
    }

    private static bool SameOptions(Question question, QuestionContent content)
    {
        var current = question.Options;
        if (current.Count != content.Options.Count)
        {
            return false;
        }

        return !current.Where((o, i) => o.Text != content.Options[i].Text.Trim() || o.IsCorrect != content.Options[i].IsCorrect).Any();
    }

    /// <summary>True when the content verifies the source on or after the date it was flagged, so the flag has to be cleared.</summary>
    private static bool IsSourceMarkCleared(Question question, QuestionContent content) =>
        content.SourceVerifiedOn >= question.SourceChangedOn;

    private static bool SameQuestion(Question question, Guid? topicId, Guid? practicalCaseId, Guid? officialExamId, QuestionContent content) =>
        question.TopicId == topicId
        && question.PracticalCaseId == practicalCaseId
        && question.OfficialExamId == officialExamId
        && question.Statement == content.Statement.Trim()
        && question.Explanation == content.Explanation.Trim()
        && question.LegalReference == content.LegalReference.Trim()
        && question.SourceUrl == SourceUrlPolicy.Normalize(content.SourceUrl)
        && question.SourceVerifiedOn == content.SourceVerifiedOn
        && !IsSourceMarkCleared(question, content)
        && SameOptions(question, content);

    private async Task<ImportReport> ApplyAsync(IReadOnlyList<ExamContent> exams, bool dryRun, CancellationToken ct)
    {
        var examCounts = new Counter();
        var topicCounts = new Counter();
        var questionCounts = new Counter();
        var caseCounts = new Counter();
        var exerciseCounts = new Counter();
        var officialExamCounts = new Counter();
        var reviewSheetCounts = new Counter();
        var warnings = new List<string>();

        var slugs = exams.Select(e => e.Slug).ToList();
        var contentKeys = exams.SelectMany(e => e.Topics).SelectMany(t => t.Questions)
            .Concat(exams.SelectMany(e => e.PracticalCases).SelectMany(c => c.TestQuestions))
            .Concat(exams.SelectMany(e => e.OfficialExamItems).SelectMany(o => o.Questions).Select(q => q.Question))
            .Select(q => q.Key).ToHashSet(StringComparer.Ordinal);
        var keyList = contentKeys.ToList();
        var contentCaseKeys = exams.SelectMany(e => e.PracticalCases).Select(c => c.Key).ToHashSet(StringComparer.Ordinal);
        var caseKeyList = contentCaseKeys.ToList();

        var dbExams = await db.Exams.Where(e => slugs.Contains(e.Slug)).ToDictionaryAsync(e => e.Slug, StringComparer.Ordinal, ct);
        var examIds = dbExams.Values.Select(e => e.Id).ToList();
        var dbTopics = await db.Topics.Where(t => examIds.Contains(t.ExamId)).ToListAsync(ct);
        var topicIds = dbTopics.Select(t => t.Id).ToList();
        var dbCases = await db.PracticalCases
            .Where(c => examIds.Contains(c.ExamId) || caseKeyList.Contains(c.Key))
            .ToDictionaryAsync(c => c.Key, StringComparer.Ordinal, ct);
        var caseIds = dbCases.Values.Select(c => c.Id).ToList();
        var dbOfficialExams = await db.OfficialExams.Where(o => examIds.Contains(o.ExamId)).ToListAsync(ct);
        var officialExamIds = dbOfficialExams.Select(o => o.Id).ToList();
        var dbQuestions = await db.Questions
            .Where(q => (q.TopicId != null && topicIds.Contains(q.TopicId.Value))
                || (q.PracticalCaseId != null && caseIds.Contains(q.PracticalCaseId.Value))
                || (q.OfficialExamId != null && officialExamIds.Contains(q.OfficialExamId.Value))
                || keyList.Contains(q.Key))
            .ToDictionaryAsync(q => q.Key, StringComparer.Ordinal, ct);

        var dbExercises = await db.ExamExercises.Where(x => examIds.Contains(x.ExamId)).ToListAsync(ct);
        var dbReviewSheets = await db.ReviewSheets.Where(s => examIds.Contains(s.ExamId)).ToListAsync(ct);

        foreach (var content in exams)
        {
            var exam = UpsertExam(content, dbExams, examCounts);
            var existingTopics = dbTopics.Where(t => t.ExamId == exam.Id).ToList();
            var topicIdsBySlug = UpsertTopics(exam, content, existingTopics, topicCounts, warnings);

            foreach (var topic in content.Topics)
            {
                foreach (var question in topic.Questions)
                {
                    UpsertQuestion(question, topicIdsBySlug[topic.Slug], null, null, dbQuestions, questionCounts);
                }
            }

            UpsertExercises(exam, content, dbExercises, exerciseCounts);
            UpsertReviewSheets(exam, content, topicIdsBySlug, dbReviewSheets, reviewSheetCounts);

            foreach (var practicalCase in content.PracticalCases)
            {
                var dbCase = UpsertPracticalCase(practicalCase, exam.Id, dbCases, caseCounts);
                foreach (var question in practicalCase.TestQuestions)
                {
                    UpsertQuestion(question, null, dbCase.Id, null, dbQuestions, questionCounts);
                }
            }

            UpsertOfficialExams(exam, content, dbOfficialExams, dbQuestions, officialExamCounts, questionCounts);

            foreach (var practicalCase in dbCases.Values.Where(c => c.IsActive && c.ExamId == exam.Id && !contentCaseKeys.Contains(c.Key)))
            {
                practicalCase.Deactivate();
                caseCounts.Deactivated++;
            }

            // Questions of this exam's topics (including topics no longer in the content) that are gone from the content.
            var examTopicIds = existingTopics.Select(t => t.Id).ToHashSet();
            foreach (var question in dbQuestions.Values.Where(q => q.IsActive && q.TopicId is { } ownerTopicId && examTopicIds.Contains(ownerTopicId) && !contentKeys.Contains(q.Key)))
            {
                question.Deactivate();
                questionCounts.Deactivated++;
            }

            // Questions of this exam's test cases that are gone from the content (or whose case is gone).
            var examCaseIds = dbCases.Values.Where(c => c.ExamId == exam.Id).Select(c => c.Id).ToHashSet();
            var caseKeysById = dbCases.Values.ToDictionary(c => c.Id, c => c.Key);
            foreach (var question in dbQuestions.Values.Where(q => q.IsActive
                && q.PracticalCaseId is { } ownerCaseId
                && examCaseIds.Contains(ownerCaseId)
                && (!contentCaseKeys.Contains(caseKeysById[ownerCaseId]) || !contentKeys.Contains(q.Key))))
            {
                question.Deactivate();
                questionCounts.Deactivated++;
            }
        }

        await db.SaveChangesAsync(ct);
        return new ImportReport(
            examCounts.ToCounts(),
            topicCounts.ToCounts(),
            questionCounts.ToCounts(),
            caseCounts.ToCounts(),
            warnings,
            dryRun,
            exerciseCounts.ToCounts(),
            officialExamCounts.ToCounts(),
            reviewSheetCounts.ToCounts());
    }

    /// <summary>
    /// Upserts the official exams of an exam by slug, with their questions. An official exam that is gone from the content is deactivated,
    /// and so are its questions, and a question that is gone from an exam is deactivated too (never deleted: attempts reference them).
    /// </summary>
    private void UpsertOfficialExams(
        Exam exam,
        ExamContent content,
        List<OfficialExam> dbOfficialExams,
        Dictionary<string, Question> dbQuestions,
        Counter counts,
        Counter questionCounts)
    {
        foreach (var item in content.OfficialExamItems)
        {
            try
            {
                var candidate = OfficialExam.Create(
                    exam.Id, item.Slug, item.Title, item.Organization, item.CallReference, item.HeldOn, item.DurationMinutes, item.PassScore, item.Sources, item.Parts, item.Cases);
                var official = dbOfficialExams.FirstOrDefault(o => o.ExamId == exam.Id && o.Slug == candidate.Slug);
                var isNew = official is null;
                var changed = false;
                if (official is null)
                {
                    official = candidate;
                    db.OfficialExams.Add(official);
                    dbOfficialExams.Add(official);
                }
                else if (!official.HasSameDetailsAs(candidate))
                {
                    official.Update(
                        item.Title, item.Organization, item.CallReference, item.HeldOn, item.DurationMinutes, item.PassScore, item.Sources, item.Parts, item.Cases);
                    changed = true;
                }

                var placements = new List<OfficialExamQuestionData>();
                foreach (var question in item.Questions)
                {
                    var dbQuestion = UpsertQuestion(question.Question, null, null, official.Id, dbQuestions, questionCounts);
                    placements.Add(new OfficialExamQuestionData(
                        dbQuestion.Id, question.Number, question.PartNumber, question.IsReserve, question.IsAnnulled, question.CaseCode, question.OutdatedNote));
                }

                changed |= official.SetQuestions(placements);

                if (isNew)
                {
                    counts.Created++;
                }
                else
                {
                    if (changed)
                    {
                        counts.Updated++;
                    }

                    if (!official.IsActive)
                    {
                        official.Activate();
                        counts.Reactivated++;
                    }
                }
            }
            catch (DomainRuleException ex)
            {
                throw new ContentImportException($"No se puede importar el examen oficial '{item.Slug}': {ex.Message} [{ex.Code}]", ex);
            }
        }

        var slugs = content.OfficialExamItems.Select(o => o.Slug).ToHashSet(StringComparer.Ordinal);
        var examOfficialExams = dbOfficialExams.Where(o => o.ExamId == exam.Id).ToList();
        foreach (var official in examOfficialExams.Where(o => o.IsActive && !slugs.Contains(o.Slug)))
        {
            official.Deactivate();
            counts.Deactivated++;
        }

        // Questions of this exam's official exams (including the ones no longer in the content) that are gone from the content.
        var officialIds = examOfficialExams.Select(o => o.Id).ToHashSet();
        var contentKeys = content.OfficialExamItems.SelectMany(o => o.Questions).Select(q => q.Question.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var question in dbQuestions.Values.Where(q => q.IsActive
            && q.OfficialExamId is { } ownerId
            && officialIds.Contains(ownerId)
            && !contentKeys.Contains(q.Key)))
        {
            question.Deactivate();
            questionCounts.Deactivated++;
        }
    }

    /// <summary>Upserts the exercises by number. Exercises no longer in the file are deleted (counted as Deactivated): nothing references them.</summary>
    private void UpsertExercises(Exam exam, ExamContent content, List<ExamExercise> dbExercises, Counter counts)
    {
        var existing = dbExercises.Where(x => x.ExamId == exam.Id).ToDictionary(x => x.Number);
        var exercises = content.Exercises ?? [];
        foreach (var item in exercises)
        {
            if (!existing.TryGetValue(item.Number, out var exercise))
            {
                db.ExamExercises.Add(ExamExercise.Create(
                    exam.Id, item.Number, item.Title, item.QuestionCount, item.DurationMinutes, item.MaxScore, item.PenaltyRatio, item.Sections));
                counts.Created++;
                continue;
            }

            if (exercise.Title != item.Title.Trim()
                || exercise.QuestionCount != item.QuestionCount
                || exercise.DurationMinutes != item.DurationMinutes
                || exercise.MaxScore != item.MaxScore
                || exercise.PenaltyRatio != item.PenaltyRatio
                || !exercise.Sections.SequenceEqual(item.Sections.Select(s => s.Trim())))
            {
                exercise.Update(item.Number, item.Title, item.QuestionCount, item.DurationMinutes, item.MaxScore, item.PenaltyRatio, item.Sections);
                counts.Updated++;
            }
        }

        var numbers = exercises.Select(e => e.Number).ToHashSet();
        foreach (var removed in existing.Values.Where(x => !numbers.Contains(x.Number)))
        {
            db.ExamExercises.Remove(removed);
            counts.Deactivated++;
        }
    }

    /// <summary>
    /// Upserts the review sheets by slug. Sheets no longer in the content are deleted (counted as Deactivated):
    /// no user data points to a sheet.
    /// </summary>
    private void UpsertReviewSheets(
        Exam exam,
        ExamContent content,
        Dictionary<string, Guid> topicIdsBySlug,
        List<ReviewSheet> dbReviewSheets,
        Counter counts)
    {
        var existing = dbReviewSheets.Where(s => s.ExamId == exam.Id).ToDictionary(s => s.Slug, StringComparer.Ordinal);
        foreach (var item in content.ReviewSheetItems)
        {
            var topicId = topicIdsBySlug[item.TopicSlug];
            try
            {
                if (!existing.TryGetValue(item.Slug, out var sheet))
                {
                    db.ReviewSheets.Add(ReviewSheet.Create(exam.Id, topicId, item.Slug, item.Title, item.Sources, item.SourceVerifiedOn, item.Sections));
                    counts.Created++;
                }
                else if (!sheet.HasSameDetailsAs(topicId, item.Title, item.Sources, item.SourceVerifiedOn, item.Sections))
                {
                    sheet.Update(topicId, item.Title, item.Sources, item.SourceVerifiedOn, item.Sections);
                    counts.Updated++;
                }
            }
            catch (DomainRuleException ex)
            {
                throw new ContentImportException($"No se puede importar la ficha '{item.Slug}': {ex.Message} [{ex.Code}]", ex);
            }
        }

        var slugs = content.ReviewSheetItems.Select(s => s.Slug).ToHashSet(StringComparer.Ordinal);
        foreach (var removed in existing.Values.Where(s => !slugs.Contains(s.Slug)))
        {
            db.ReviewSheets.Remove(removed);
            counts.Deactivated++;
        }
    }

    private Exam UpsertExam(ExamContent content, Dictionary<string, Exam> dbExams, Counter counts)
    {
        if (!dbExams.TryGetValue(content.Slug, out var exam))
        {
            exam = Exam.Create(content.Slug, content.Name, content.Organization, content.Group);
            db.Exams.Add(exam);
            dbExams[content.Slug] = exam;
            counts.Created++;
            return exam;
        }

        var changed = false;
        if (exam.Name != content.Name.Trim() || exam.Organization != content.Organization.Trim() || exam.Group != content.Group.Trim())
        {
            exam.Update(content.Name, content.Organization, content.Group);
            changed = true;
        }

        if (!exam.IsActive)
        {
            exam.Activate();
            counts.Reactivated++;
        }

        if (changed)
        {
            counts.Updated++;
        }

        return exam;
    }

    private Dictionary<string, Guid> UpsertTopics(Exam exam, ExamContent content, List<Topic> existing, Counter counts, List<string> warnings)
    {
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var bySlug = existing.ToDictionary(t => t.Slug, StringComparer.Ordinal);
        foreach (var topicContent in content.Topics)
        {
            var section = string.IsNullOrWhiteSpace(topicContent.Section) ? null : topicContent.Section.Trim();
            if (bySlug.TryGetValue(topicContent.Slug, out var topic))
            {
                if (topic.Number != topicContent.Number || topic.Title != topicContent.Title.Trim() || topic.Section != section)
                {
                    topic.Update(topicContent.Number, topicContent.Title, topicContent.Section);
                    counts.Updated++;
                }
            }
            else
            {
                topic = Topic.Create(exam.Id, topicContent.Slug, topicContent.Number, topicContent.Title, topicContent.Section);
                db.Topics.Add(topic);
                counts.Created++;
            }

            ids[topicContent.Slug] = topic.Id;
        }

        var contentSlugs = content.Topics.Select(t => t.Slug).ToHashSet(StringComparer.Ordinal);
        warnings.AddRange(existing
            .Where(t => !contentSlugs.Contains(t.Slug))
            .Select(t => $"El tema '{t.Slug}' de la oposición '{exam.Slug}' ya no está en el contenido; se deja como está."));
        return ids;
    }

    private Question UpsertQuestion(
        QuestionContent content,
        Guid? topicId,
        Guid? practicalCaseId,
        Guid? officialExamId,
        Dictionary<string, Question> dbQuestions,
        Counter counts)
    {
        var options = content.Options;
        if (!dbQuestions.TryGetValue(content.Key, out var question))
        {
            question = officialExamId is { } examId
                ? Question.CreateForOfficialExam(examId, content.Key, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn)
                : practicalCaseId is { } caseId
                    ? Question.CreateForPracticalCase(caseId, content.Key, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn)
                    : Question.Create(topicId!.Value, content.Key, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn);
            db.Questions.Add(question);
            dbQuestions[content.Key] = question;
            counts.Created++;
            return question;
        }

        if (!SameQuestion(question, topicId, practicalCaseId, officialExamId, content))
        {
            try
            {
                if (officialExamId is { } examId)
                {
                    question.UpdateForOfficialExam(examId, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn);
                }
                else if (practicalCaseId is { } caseId)
                {
                    question.UpdateForPracticalCase(caseId, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn);
                }
                else
                {
                    question.Update(topicId!.Value, content.Statement, content.Explanation, content.LegalReference, options, content.SourceUrl, content.SourceVerifiedOn);
                }
            }
            catch (DomainRuleException ex)
            {
                throw new ContentImportException($"No se puede importar la pregunta '{content.Key}': {ex.Message} [{ex.Code}]", ex);
            }

            counts.Updated++;
        }

        if (!question.IsActive)
        {
            question.Activate();
            counts.Reactivated++;
        }

        return question;
    }

    private static bool SamePracticalCase(PracticalCase practicalCase, Guid examId, PracticalCaseContent content)
    {
        if (practicalCase.Format != content.Format
            || practicalCase.ExamId != examId
            || practicalCase.Title != content.Title.Trim()
            || practicalCase.Section != (string.IsNullOrWhiteSpace(content.Section) ? null : content.Section.Trim())
            || practicalCase.Statement != content.Statement.Trim()
            || practicalCase.EstimatedMinutes != content.EstimatedMinutes
            || practicalCase.Parts.Count != content.Parts.Count)
        {
            return false;
        }

        return !practicalCase.Parts.Where((part, i) => !SamePart(part, content.Parts[i])).Any();
    }

    private static bool SamePart(PracticalCasePart part, PracticalCasePartData data) =>
        part.Statement == data.Statement.Trim()
        && part.ModelAnswer == data.ModelAnswer.Trim()
        && part.Criteria.SequenceEqual(data.Criteria.Select(c => new GradingCriterion(c.Description.Trim(), c.Points)));

    private PracticalCase UpsertPracticalCase(PracticalCaseContent content, Guid examId, Dictionary<string, PracticalCase> dbCases, Counter counts)
    {
        if (!dbCases.TryGetValue(content.Key, out var practicalCase))
        {
            practicalCase = content.Format == PracticalCaseFormat.Test
                ? PracticalCase.CreateTest(examId, content.Key, content.Title, content.Section, content.Statement, content.EstimatedMinutes)
                : PracticalCase.Create(examId, content.Key, content.Title, content.Section, content.Statement, content.EstimatedMinutes, content.Parts);
            db.PracticalCases.Add(practicalCase);
            dbCases[content.Key] = practicalCase;
            counts.Created++;
            return practicalCase;
        }

        if (!SamePracticalCase(practicalCase, examId, content))
        {
            try
            {
                if (content.Format == PracticalCaseFormat.Test)
                {
                    practicalCase.UpdateTest(examId, content.Title, content.Section, content.Statement, content.EstimatedMinutes);
                }
                else
                {
                    practicalCase.Update(examId, content.Title, content.Section, content.Statement, content.EstimatedMinutes, content.Parts);
                }
            }
            catch (DomainRuleException ex)
            {
                throw new ContentImportException($"No se puede importar el supuesto '{content.Key}': {ex.Message} [{ex.Code}]", ex);
            }

            counts.Updated++;
        }

        if (!practicalCase.IsActive)
        {
            practicalCase.Activate();
            counts.Reactivated++;
        }

        return practicalCase;
    }

    private sealed class Counter
    {
        public int Created { get; set; }
        public int Updated { get; set; }
        public int Deactivated { get; set; }
        public int Reactivated { get; set; }

        public ImportCounts ToCounts() => new(Created, Updated, Deactivated, Reactivated);
    }
}

/// <summary>Registration of the content import services.</summary>
public static class ContentServiceCollectionExtensions
{
    public static IServiceCollection AddContentImport(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddScoped<ContentImporter>();
    }
}