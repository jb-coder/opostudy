using Microsoft.Extensions.DependencyInjection;

using OpoStudy.Domain.Exams;
using OpoStudy.Domain.PracticalCases;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Api.IntegrationTests;

/// <summary>Content seeded for one test: every call uses unique slugs and keys, so tests do not interfere.</summary>
/// <param name="Exam">Active exam.</param>
/// <param name="Topic1">Topic 1 of <paramref name="Exam"/>: active questions plus one inactive.</param>
/// <param name="Topic2">Topic 2 of <paramref name="Exam"/>: 3 active questions.</param>
/// <param name="EmptyTopic">Topic 3 of <paramref name="Exam"/>: only an inactive question.</param>
/// <param name="InactiveExam">Inactive exam with one topic and one question.</param>
/// <param name="InactiveExamTopic">Topic of <paramref name="InactiveExam"/>.</param>
/// <param name="OtherExam">Active exam, different from <paramref name="Exam"/>, with one topic.</param>
/// <param name="OtherExamTopic">Topic of <paramref name="OtherExam"/>.</param>
/// <param name="PracticalCases">Practical cases of <paramref name="Exam"/> (keys ordered: A, B; C is inactive) and one of <paramref name="InactiveExam"/>.</param>
/// <param name="Exercise1">Exercise 1 of <paramref name="Exam"/>: 3 questions, 10 minutes, out of 10, drawn from "Block I" (4 active questions).</param>
/// <param name="Exercise2">Exercise 2 of <paramref name="Exam"/>: 5 questions from "Block I", so there are not enough.</param>
/// <param name="Questions">Every seeded question by id (with its options, so the correct one is known).</param>
internal sealed record SeededContent(
    Exam Exam,
    Topic Topic1,
    Topic Topic2,
    Topic EmptyTopic,
    Exam InactiveExam,
    Topic InactiveExamTopic,
    Exam OtherExam,
    Topic OtherExamTopic,
    IReadOnlyDictionary<Guid, Question> Questions,
    SeededPracticalCases PracticalCases,
    ExamExercise Exercise1,
    ExamExercise Exercise2)
{
    public IEnumerable<Question> ActiveQuestionsOf(Topic topic) =>
        Questions.Values.Where(q => q.TopicId == topic.Id && q.IsActive);

    public Question InactiveQuestionOf(Topic topic) =>
        Questions.Values.Single(q => q.TopicId == topic.Id && !q.IsActive);
}

internal static class ContentSeeder
{
    /// <summary>Flags the questions as under review (their norm changed on <paramref name="changedOn"/>), as the Worker does.</summary>
    public static async Task MarkSourceChangedAsync(IServiceProvider services, DateOnly changedOn, params Guid[] questionIds)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        foreach (var question in db.Questions.Where(q => questionIds.Contains(q.Id)).ToList())
        {
            question.MarkSourceChanged(changedOn);
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public static async Task<SeededContent> SeedAsync(IServiceProvider services, int activeQuestionsInTopic1 = 4)
    {
        var id = Guid.NewGuid().ToString("N");
        var exam = Exam.Create($"exam-{id}", $"Exam {id}", "Test organization", "C1");
        var inactiveExam = Exam.Create($"inactive-{id}", $"Inactive {id}", "Test organization", "C1");
        inactiveExam.Deactivate();
        var otherExam = Exam.Create($"other-{id}", $"Other {id}", "Test organization", "C1");

        var topic1 = Topic.Create(exam.Id, "topic-1", 1, "Topic one", "Block I");
        var topic2 = Topic.Create(exam.Id, "topic-2", 2, "Topic two", null);
        var emptyTopic = Topic.Create(exam.Id, "topic-3", 3, "Empty topic", null);
        var inactiveExamTopic = Topic.Create(inactiveExam.Id, "topic-1", 1, "Inactive exam topic", null);
        var otherExamTopic = Topic.Create(otherExam.Id, "topic-1", 1, "Other exam topic", null);

        var questions = new List<Question>();
        for (var i = 0; i < activeQuestionsInTopic1; i++)
        {
            questions.Add(NewQuestion(topic1, id, "t1", i, correctIndex: i % 4));
        }

        var inactive = NewQuestion(topic1, id, "t1-inactive", 0, correctIndex: 0);
        inactive.Deactivate();
        questions.Add(inactive);

        for (var i = 0; i < 3; i++)
        {
            questions.Add(NewQuestion(topic2, id, "t2", i, correctIndex: 1));
        }

        var emptyTopicQuestion = NewQuestion(emptyTopic, id, "t3-inactive", 0, correctIndex: 2);
        emptyTopicQuestion.Deactivate();
        questions.Add(emptyTopicQuestion);

        questions.Add(NewQuestion(inactiveExamTopic, id, "inactive-exam", 0, correctIndex: 0));
        questions.Add(NewQuestion(otherExamTopic, id, "other-exam", 0, correctIndex: 3));

        var caseA = NewCase(exam, id, "a", partCount: 2);
        var caseB = NewCase(exam, id, "b", partCount: 3);
        var caseC = NewCase(exam, id, "c", partCount: 1);
        caseC.Deactivate();
        var caseOfInactiveExam = NewCase(inactiveExam, id, "inactive-exam", partCount: 1);

        var exercise1 = ExamExercise.Create(exam.Id, 1, "Exercise one", 3, 10, 10m, 0.5m, ["Block I"]);
        var exercise2 = ExamExercise.Create(exam.Id, 2, "Exercise two", 5, 10, 10m, 0.5m, ["Block I"]);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.AddRange(exam, inactiveExam, otherExam, topic1, topic2, emptyTopic, inactiveExamTopic, otherExamTopic);
        db.AddRange(questions);
        db.AddRange(caseA, caseB, caseC, caseOfInactiveExam);
        db.AddRange(exercise1, exercise2);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return new SeededContent(
            exam,
            topic1,
            topic2,
            emptyTopic,
            inactiveExam,
            inactiveExamTopic,
            otherExam,
            otherExamTopic,
            questions.ToDictionary(q => q.Id),
            new SeededPracticalCases(caseA, caseB, caseC, caseOfInactiveExam),
            exercise1,
            exercise2);
    }

    /// <summary>
    /// Adds a test practical case to <c>content.Exam</c> (spec 0038) with <paramref name="questionCount"/> active questions
    /// (keys ordered 01, 02… but inserted in reverse) and one more, inactive, question.
    /// </summary>
    public static async Task<SeededTestCase> SeedTestCaseAsync(IServiceProvider services, SeededContent content, int questionCount = 5)
    {
        var id = Guid.NewGuid().ToString("N");
        var practicalCase = PracticalCase.CreateTest(content.Exam.Id, $"{id}/practical-cases/test", "Test case", "Section test", "COMMON-STATEMENT of the test case", 25);
        var questions = Enumerable.Range(1, questionCount)
            .Select(i => Question.CreateForPracticalCase(
                practicalCase.Id,
                $"{id}/practical-cases/test/{i:00}",
                $"Case question {i}?",
                $"Case explanation {i}",
                $"PostgreSQL 17, {i}",
                [.. Enumerable.Range(0, 4).Select(o => new AnswerOptionData($"Case option {o}", o == 1))]))
            .ToList();
        var inactive = Question.CreateForPracticalCase(
            practicalCase.Id,
            $"{id}/practical-cases/test/99",
            "Inactive case question?",
            "Inactive explanation",
            "PostgreSQL 17, 99",
            [new("A", true), new("B", false)]);
        inactive.Deactivate();

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(practicalCase);
        db.AddRange(Enumerable.Reverse(questions));
        db.Add(inactive);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return new SeededTestCase(practicalCase, questions, inactive);
    }

    /// <summary>
    /// Adds an official exam (spec 0060) to <c>content.Exam</c>, 90 minutes, 14 points, pass score 8:
    /// part 1 (questions 1-4, reserve 51, out of 8, minimum 4, a wrong answer subtracts 1/2 of a correct one) and
    /// part 2 (questions 5-7, reserves 52 and 53, out of 6, no minimum, penalty 1/3). Question 6 is annulled, so reserve 52 replaces it
    /// and reserve 53 is not used. Questions 5 and 6 belong to case "A"; question 2 has an outdated note.
    /// The correct option of question <c>n</c> is the one with order <c>n % 4</c>.
    /// </summary>
    public static async Task<SeededOfficialExam> SeedOfficialExamAsync(IServiceProvider services, SeededContent content, bool isActive = true)
    {
        var id = Guid.NewGuid().ToString("N");
        var official = OfficialExam.Create(
            content.Exam.Id,
            $"official-{id}",
            $"Official exam {id}",
            "Junta de Andalucía",
            "Acceso libre, OEP 2023",
            new DateOnly(2025, 2, 22),
            90,
            8m,
            [new OfficialExamSource("Cuestionario", "https://example.org/cuestionario.pdf"), new OfficialExamSource("Plantilla definitiva", "https://example.org/plantilla.pdf")],
            [new OfficialExamPart(1, "Primera parte", 4, 8m, 4m, 2), new OfficialExamPart(2, "Segunda parte", 3, 6m, null, 3)],
            [new OfficialExamCase("A", "Supuesto A", "COMMON-CASE-STATEMENT of the case A")]);
        if (!isActive)
        {
            official.Deactivate();
        }

        (int Number, int Part, bool Reserve, bool Annulled)[] layout =
        [
            (1, 1, false, false), (2, 1, false, false), (3, 1, false, false), (4, 1, false, false), (51, 1, true, false),
            (5, 2, false, false), (6, 2, false, true), (7, 2, false, false), (52, 2, true, false), (53, 2, true, false),
        ];
        var questions = layout.ToDictionary(
            q => q.Number,
            q => Question.CreateForOfficialExam(
                official.Id,
                $"official/{official.Slug}/{q.Number:D3}",
                $"Official statement {q.Number}?",
                $"SECRET-EXPLANATION {q.Number}",
                $"SECRET-LEGAL-REFERENCE {q.Number}",
                [.. Enumerable.Range(0, 4).Select(o => new AnswerOptionData($"Official option {o}", o == q.Number % 4))],
                q.Number == 2 ? "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9" : null));
        official.SetQuestions([.. layout.Select(q => new OfficialExamQuestionData(
            questions[q.Number].Id,
            q.Number,
            q.Part,
            q.Reserve,
            q.Annulled,
            q.Number is 5 or 6 ? "A" : null,
            q.Number == 2 ? "SECRET-OUTDATED-NOTE" : null))]);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
        db.Add(official);
        db.AddRange(questions.Values);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return new SeededOfficialExam(official, questions);
    }

    private static Question NewQuestion(Topic topic, string id, string prefix, int index, int correctIndex) =>
        Question.Create(
            topic.Id,
            $"{id}/{prefix}/{index}",
            $"Statement {prefix} {index}?",
            $"Explanation {prefix} {index}",
            $"CE art. {index + 1}",
            [.. Enumerable.Range(0, 4).Select(o => new AnswerOptionData($"Option {o}", o == correctIndex))],
            index == 0 ? $"https://www.boe.es/buscar/act.php?id=BOE-A-1978-31229#a{index + 1}" : null);

    private static PracticalCase NewCase(Exam exam, string id, string suffix, int partCount) =>
        PracticalCase.Create(
            exam.Id,
            $"{id}/practical-cases/{suffix}",
            $"Case {suffix}",
            suffix == "a" ? "Section a" : null,
            $"Statement of case {suffix}",
            30,
            [.. Enumerable.Range(0, partCount).Select(i => new PracticalCasePartData(
                $"Part {i} of {suffix}",
                $"SECRET-MODEL-ANSWER {i}",
                [new GradingCriterionData($"SECRET-CRITERION {i}", 2), new GradingCriterionData("Another criterion", 3)]))]);
}

/// <summary>An official exam and its questions by their number in the questionnaire (see <see cref="ContentSeeder.SeedOfficialExamAsync"/>).</summary>
internal sealed record SeededOfficialExam(OfficialExam Exam, IReadOnlyDictionary<int, Question> Questions)
{
    public Guid Id(int number) => Questions[number].Id;

    public Guid CorrectOption(int number) => Questions[number].CorrectOption.Id;

    public Guid WrongOption(int number) => Questions[number].Options.First(o => !o.IsCorrect).Id;
}

internal sealed record SeededPracticalCases(
    PracticalCase CaseA,
    PracticalCase CaseB,
    PracticalCase InactiveCase,
    PracticalCase CaseOfInactiveExam);
/// <summary>A test practical case: its active questions in key order and one inactive question.</summary>
internal sealed record SeededTestCase(PracticalCase Case, IReadOnlyList<Question> Questions, Question InactiveQuestion);
