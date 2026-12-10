using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using OpoStudy.Contracts.MockExams;
using OpoStudy.Contracts.OfficialExams;
using OpoStudy.Contracts.Progress;
using OpoStudy.Contracts.Quizzes;
using OpoStudy.Domain.Exams;
using OpoStudy.Infrastructure.Persistence;

using Shouldly;

namespace OpoStudy.Api.IntegrationTests;

public sealed class OfficialExamsEndpointsTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static Uri ListUri(Guid examId) => new($"/api/v1/exams/{examId}/official-exams", UriKind.Relative);

    private static Uri StartUri(Guid officialExamId) => new($"/api/v1/official-exams/{officialExamId}/attempts", UriKind.Relative);

    private static Uri SubmissionUri(Guid attemptId) => new($"/api/v1/official-exam-attempts/{attemptId}/submission", UriKind.Relative);

    private static Uri ResultUri(Guid attemptId) => new($"/api/v1/official-exam-attempts/{attemptId}/result", UriKind.Relative);

    private static async Task<OfficialExamAttemptResponse> StartAsync(HttpClient client, SeededOfficialExam official)
    {
        var response = await client.PostAsync(StartUri(official.Exam.Id), null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var attempt = await response.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct);
        return attempt.ShouldNotBeNull();
    }

    private static async Task<SubmitOfficialExamResponse> SubmitAsync(HttpClient client, Guid attemptId, params MockExamAnswer[] answers)
    {
        var response = await client.PostAsJsonAsync(SubmissionUri(attemptId), new SubmitMockExamRequest(answers), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SubmitOfficialExamResponse>(Ct);
        return body.ShouldNotBeNull();
    }

    private static MockExamAnswer Correct(SeededOfficialExam official, int number) => new(official.Id(number), official.CorrectOption(number));

    private static MockExamAnswer Wrong(SeededOfficialExam official, int number) => new(official.Id(number), official.WrongOption(number));

    private static async Task<List<OfficialExamSummaryResponse>> ListAsync(HttpClient client, Guid examId)
    {
        var list = await client.GetFromJsonAsync<List<OfficialExamSummaryResponse>>(ListUri(examId), Ct);
        return list.ShouldNotBeNull();
    }

    private WebApplicationFactory<Program> WithTime(FakeTimeProvider time) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(time);
        }));

    [Fact]
    public async Task OfficialExamRoutes_WithoutToken_Return401()
    {
        using var client = factory.CreateClient();

        (await client.GetAsync(ListUri(Guid.NewGuid()), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostAsync(StartUri(Guid.NewGuid()), null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostAsJsonAsync(SubmissionUri(Guid.NewGuid()), new SubmitMockExamRequest([]), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.GetAsync(ResultUri(Guid.NewGuid()), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_WithUnknownExam_Returns404()
    {
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.GetAsync(ListUri(Guid.NewGuid()), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exam.not_found");
    }

    [Fact]
    public async Task List_WithoutAttempts_ReturnsTheActiveOfficialExamsWithoutBestAttempt()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        await ContentSeeder.SeedOfficialExamAsync(factory.Services, content, isActive: false);
        using var client = factory.CreateClientFor(NewUid());

        var list = await ListAsync(client, content.Exam.Id);

        var summary = list.ShouldHaveSingleItem();
        summary.Id.ShouldBe(official.Exam.Id);
        summary.Title.ShouldBe(official.Exam.Title);
        summary.Organization.ShouldBe("Junta de Andalucía");
        summary.HeldOn.ShouldBe(new DateOnly(2025, 2, 22));
        summary.QuestionCount.ShouldBe(7);
        summary.ReserveCount.ShouldBe(3);
        summary.DurationMinutes.ShouldBe(90);
        summary.MaxScore.ShouldBe(14m);
        summary.PassScore.ShouldBe(8m);
        summary.Parts.Select(p => (p.Number, p.OrdinaryCount, p.MaxScore, p.PassScore, p.PenaltyDivisor)).ShouldBe([(1, 4, 8m, 4m, 2), (2, 3, 6m, null, 3)]);
        summary.Sources.Select(s => s.Label).ShouldBe(["Cuestionario", "Plantilla definitiva"]);
        summary.BestAttempt.ShouldBeNull();
        summary.SubmittedAttempts.ShouldBe(0);
    }

    [Fact]
    public async Task List_WithOfficialExamsOfSeveralDates_OrdersThemFromNewestToOldest()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var older = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var exam = await db.OfficialExams.SingleAsync(e => e.Id == older.Exam.Id, Ct);
            exam.Update(exam.Title, exam.Organization, exam.CallReference, new DateOnly(2020, 1, 1), exam.DurationMinutes, exam.PassScore, exam.Sources, exam.Parts, exam.Cases);
            await db.SaveChangesAsync(Ct);
        }

        var newer = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());

        var list = await ListAsync(client, content.Exam.Id);

        list.Select(e => e.Id).ShouldBe([newer.Exam.Id, older.Exam.Id]);
    }

    [Fact]
    public async Task List_WithAttempts_ReturnsTheBestOneAndCountsOnlySubmittedAttempts()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var weak = await StartAsync(client, official);
        await SubmitAsync(client, weak.Id, Correct(official, 1));
        var strong = await StartAsync(client, official);
        await SubmitAsync(client, strong.Id, Correct(official, 1), Correct(official, 2), Correct(official, 3), Correct(official, 4), Correct(official, 5), Correct(official, 7), Correct(official, 52));
        await StartAsync(client, official); // never submitted

        var summary = (await ListAsync(client, content.Exam.Id)).ShouldHaveSingleItem();

        summary.SubmittedAttempts.ShouldBe(2);
        var best = summary.BestAttempt.ShouldNotBeNull();
        best.AttemptId.ShouldBe(strong.Id);
        best.Score.ShouldBe(14m);
        best.Passed.ShouldBeTrue();
    }

    [Fact]
    public async Task List_WithTwoAttemptsWithTheSameScore_ReturnsTheMostRecentOne()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));
        using var host = WithTime(time);
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var first = await StartAsync(client, official);
        await SubmitAsync(client, first.Id, Correct(official, 1));
        time.Advance(TimeSpan.FromMinutes(5));
        var second = await StartAsync(client, official);
        await SubmitAsync(client, second.Id, Correct(official, 1));

        var summary = (await ListAsync(client, content.Exam.Id)).ShouldHaveSingleItem();

        summary.BestAttempt.ShouldNotBeNull().AttemptId.ShouldBe(second.Id);
    }

    [Fact]
    public async Task List_DoesNotShowTheAttemptsOfOtherUsers()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var owner = factory.CreateClientFor(NewUid());
        using var other = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(owner, official);
        await SubmitAsync(owner, attempt.Id, Correct(official, 1));

        var summary = (await ListAsync(other, content.Exam.Id)).ShouldHaveSingleItem();

        summary.BestAttempt.ShouldBeNull();
        summary.SubmittedAttempts.ShouldBe(0);
    }

    [Fact]
    public async Task Start_ReturnsQuestionsInQuestionnaireOrderWithoutAnswersNorAnnulments()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(StartUri(official.Exam.Id), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var json = await response.Content.ReadAsStringAsync(Ct);
        json.ShouldNotContain("isCorrect", Case.Insensitive);
        json.ShouldNotContain("explanation", Case.Insensitive);
        json.ShouldNotContain("legalReference", Case.Insensitive);
        json.ShouldNotContain("outdatedNote", Case.Insensitive);
        json.ShouldNotContain("annulled", Case.Insensitive);
        json.ShouldNotContain("SECRET");
        var attempt = await response.Content.ReadFromJsonAsync<OfficialExamAttemptResponse>(Ct);
        attempt.ShouldNotBeNull();
        response.Headers.Location?.ToString().ShouldBe($"/api/v1/official-exam-attempts/{attempt.Id}/result");
        attempt.OfficialExamId.ShouldBe(official.Exam.Id);
        attempt.DurationMinutes.ShouldBe(90);
        attempt.DeadlineAt.ShouldBe(attempt.StartedAt.AddMinutes(90));
        attempt.MaxScore.ShouldBe(14m);
        attempt.PassScore.ShouldBe(8m);
        attempt.Parts.Count.ShouldBe(2);
        attempt.Cases.ShouldHaveSingleItem().Statement.ShouldBe("COMMON-CASE-STATEMENT of the case A");
        attempt.Questions.Select(q => q.Number).ShouldBe([1, 2, 3, 4, 51, 5, 6, 7, 52, 53]);
        attempt.Questions.Select(q => q.Order).ShouldBe([.. Enumerable.Range(0, 10)]);
        attempt.Questions.Select(q => q.Part).ShouldBe([1, 1, 1, 1, 1, 2, 2, 2, 2, 2]);
        attempt.Questions.Where(q => q.IsReserve).Select(q => q.Number).ShouldBe([51, 52, 53]);
        attempt.Questions.Where(q => q.CaseCode == "A").Select(q => q.Number).ShouldBe([5, 6]);
        attempt.Questions[0].QuestionId.ShouldBe(official.Id(1));
        attempt.Questions[0].Options.Count.ShouldBe(4);
        attempt.Questions[0].Statement.ShouldBe("Official statement 1?");
    }

    [Fact]
    public async Task Start_WithUnknownOrInactiveOfficialExam_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var inactive = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content, isActive: false);
        using var client = factory.CreateClientFor(NewUid());

        var unknown = await client.PostAsync(StartUri(Guid.NewGuid()), null, Ct);
        var disabled = await client.PostAsync(StartUri(inactive.Exam.Id), null, Ct);

        await unknown.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam.not_found");
        await disabled.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam.not_found");
    }

    [Fact]
    public async Task Start_WithAnInactiveQuestion_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var question = await db.Questions.SingleAsync(q => q.Id == official.Id(52), Ct);
            question.Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        using var client = factory.CreateClientFor(NewUid());

        var response = await client.PostAsync(StartUri(official.Exam.Id), null, Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "official_exam.unavailable");
    }

    [Fact]
    public async Task Submit_WithCorrectWrongBlankAnnulledAndReserveAnswers_ReturnsScoreByPartAndOutcomes()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        // Part 1: 1 and 2 correct, 3 wrong, 4 blank, reserve 51 (unused) wrong. Part 2: 6 (annulled) correct, 52 (reserve in use) correct.
        var body = await SubmitAsync(
            client,
            attempt.Id,
            Correct(official, 1),
            Correct(official, 2),
            Wrong(official, 3),
            Wrong(official, 51),
            Correct(official, 6),
            Correct(official, 52));

        var result = body.Result;
        result.Id.ShouldBe(attempt.Id);
        result.OfficialExamId.ShouldBe(official.Exam.Id);
        result.SubmittedLate.ShouldBeFalse();
        result.MaxScore.ShouldBe(14m);
        result.PassScore.ShouldBe(8m);
        result.Score.ShouldBe(5m); // part 1: 2 x (2 - 1 / 2) = 3; part 2: 2 x 1 = 2
        result.Passed.ShouldBeFalse();

        var part1 = result.Parts.Single(p => p.Number == 1);
        (part1.EvaluableCount, part1.CorrectCount, part1.IncorrectCount, part1.BlankCount).ShouldBe((4, 2, 1, 1));
        part1.ValuePerCorrect.ShouldBe(2m);
        part1.PenaltyDivisor.ShouldBe(2);
        part1.Score.ShouldBe(3m);
        part1.MaxScore.ShouldBe(8m);
        part1.PassScore.ShouldBe(4m);
        part1.Passed.ShouldBeFalse();

        var part2 = result.Parts.Single(p => p.Number == 2);
        (part2.EvaluableCount, part2.CorrectCount, part2.IncorrectCount, part2.BlankCount).ShouldBe((3, 1, 0, 2));
        part2.ValuePerCorrect.ShouldBe(2m);
        part2.Score.ShouldBe(2m);
        part2.PassScore.ShouldBeNull();
        part2.Passed.ShouldBeTrue();

        result.Items.Select(i => i.Number).ShouldBe([1, 2, 3, 4, 51, 5, 6, 7, 52, 53]);
        result.Items.Select(i => i.Outcome).ShouldBe(
            ["Correct", "Correct", "Incorrect", "Blank", "UnusedReserve", "Blank", "Annulled", "Blank", "Correct", "UnusedReserve"]);
        result.Items[0].CorrectOptionId.ShouldBe(official.CorrectOption(1));
        result.Items[0].SelectedOptionId.ShouldBe(official.CorrectOption(1));
        result.Items[3].SelectedOptionId.ShouldBeNull();
        result.Items[1].Explanation.ShouldBe("SECRET-EXPLANATION 2");
        result.Items[1].LegalReference.ShouldBe("SECRET-LEGAL-REFERENCE 2");
        result.Items[1].SourceUrl.ShouldBe("https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9");
        result.Items[0].SourceUrl.ShouldBeNull();
        result.Items[1].OutdatedNote.ShouldBe("SECRET-OUTDATED-NOTE");
        result.Items[0].OutdatedNote.ShouldBeNull();
        result.Items[5].CaseCode.ShouldBe("A");
        result.Cases.ShouldHaveSingleItem().Code.ShouldBe("A");
        result.Sources.Count.ShouldBe(2);

        // Only the evaluable answered questions give XP and count for the daily goal: 1, 2, 3 and 52.
        body.XpGained.ShouldBeGreaterThan(0);
        var streak = await client.GetFromJsonAsync<StreakResponse>(new Uri("/api/v1/me/streak", UriKind.Relative), Ct);
        streak.ShouldNotBeNull();
        streak.AnsweredToday.ShouldBe(4);
    }

    [Fact]
    public async Task Submit_WithEveryQuestionCorrect_PassesAndReportsTheStoredScoreInTheList()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        var answers = attempt.Questions.Select(q => Correct(official, q.Number)).ToArray();

        var body = await SubmitAsync(client, attempt.Id, answers);

        body.Result.Score.ShouldBe(14m);
        body.Result.Passed.ShouldBeTrue();
        body.Result.Items.Select(i => i.Outcome).ShouldBe(
            ["Correct", "Correct", "Correct", "Correct", "UnusedReserve", "Correct", "Annulled", "Correct", "Correct", "UnusedReserve"]);
        var best = (await ListAsync(client, content.Exam.Id)).Single().BestAttempt.ShouldNotBeNull();
        best.Score.ShouldBe(14m);
        best.Passed.ShouldBeTrue();
    }

    [Fact]
    public async Task Submit_PassingTheTotalButNotThePartMinimum_Fails()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        // Part 1: only question 1 right and the rest blank: 2 points, below its minimum of 4. Part 2 full marks: 6. Total 8 = pass score.
        var body = await SubmitAsync(client, attempt.Id, Correct(official, 1), Correct(official, 5), Correct(official, 7), Correct(official, 52));

        body.Result.Score.ShouldBe(8m);
        body.Result.Parts.Single(p => p.Number == 1).Passed.ShouldBeFalse();
        body.Result.Passed.ShouldBeFalse();
    }

    [Fact]
    public async Task Submit_Twice_Returns409()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        await SubmitAsync(client, attempt.Id);

        var second = await client.PostAsJsonAsync(SubmissionUri(attempt.Id), new SubmitMockExamRequest([]), Ct);

        await second.ShouldBeProblemAsync(HttpStatusCode.Conflict, "quiz.finished");
    }

    [Fact]
    public async Task GetResult_BeforeAndAfterSubmission_Returns409Then200()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        var before = await client.GetAsync(ResultUri(attempt.Id), Ct);
        await before.ShouldBeProblemAsync(HttpStatusCode.Conflict, "official_exam_attempt.not_submitted");

        await SubmitAsync(client, attempt.Id, Correct(official, 1));
        var after = await client.GetFromJsonAsync<OfficialExamResultResponse>(ResultUri(attempt.Id), Ct);

        after.ShouldNotBeNull();
        after.Score.ShouldBe(2m);
        after.Items.Count.ShouldBe(10);
    }

    [Fact]
    public async Task GetResult_AfterAnAnnulmentIsCorrected_RecalculatesWithTheCurrentExam()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        // Question 6 is annulled when the attempt is submitted, so answering it right adds nothing.
        var submitted = await SubmitAsync(client, attempt.Id, Correct(official, 6));
        submitted.Result.Score.ShouldBe(0m);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpoStudyDbContext>();
            var exam = await db.OfficialExams.SingleAsync(e => e.Id == official.Exam.Id, Ct);
            exam.SetQuestions([.. exam.Questions.Select(q => new OfficialExamQuestionData(
                q.QuestionId, q.Number, q.PartNumber, q.IsReserve, q.Number != 6 && q.IsAnnulled, q.CaseCode, q.OutdatedNote))]);
            await db.SaveChangesAsync(Ct);
        }

        var result = await client.GetFromJsonAsync<OfficialExamResultResponse>(ResultUri(attempt.Id), Ct);

        result.ShouldNotBeNull();
        result.Score.ShouldBe(2m); // part 2 now has 3 ordinary questions without reserves: 6 / 3 per correct answer
        result.Items.Single(i => i.Number == 6).Outcome.ShouldBe("Correct");
        result.Items.Single(i => i.Number == 52).Outcome.ShouldBe("UnusedReserve");
        var best = (await ListAsync(client, content.Exam.Id)).Single().BestAttempt.ShouldNotBeNull();
        best.Score.ShouldBe(0m); // the list keeps the score stored when it was submitted
    }

    [Fact]
    public async Task SubmitAndGetResult_FromAnotherUser_Return404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var owner = factory.CreateClientFor(NewUid());
        using var other = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(owner, official);

        var submit = await other.PostAsJsonAsync(SubmissionUri(attempt.Id), new SubmitMockExamRequest([]), Ct);
        var result = await other.GetAsync(ResultUri(attempt.Id), Ct);

        await submit.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam_attempt.not_found");
        await result.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam_attempt.not_found");
        (await owner.GetAsync(ResultUri(attempt.Id), Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Submit_OnARegularQuizOrMockExamAttempt_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        using var client = factory.CreateClientFor(NewUid());
        var quizResponse = await client.PostAsJsonAsync(
            new Uri("/api/v1/quizzes", UriKind.Relative), new CreateQuizRequest(content.Exam.Id, content.Topic1.Id, 2), Ct);
        var quiz = await quizResponse.Content.ReadFromJsonAsync<QuizResponse>(Ct);
        var mockResponse = await client.PostAsJsonAsync(
            new Uri("/api/v1/mock-exams", UriKind.Relative), new CreateMockExamRequest(content.Exam.Id, 1, null), Ct);
        var mock = await mockResponse.Content.ReadFromJsonAsync<MockExamResponse>(Ct);

        var onQuiz = await client.PostAsJsonAsync(SubmissionUri(quiz!.Id), new SubmitMockExamRequest([]), Ct);
        var onMock = await client.PostAsJsonAsync(SubmissionUri(mock!.Id), new SubmitMockExamRequest([]), Ct);
        var resultOfMock = await client.GetAsync(ResultUri(mock.Id), Ct);

        await onQuiz.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam_attempt.not_found");
        await onMock.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam_attempt.not_found");
        await resultOfMock.ShouldBeProblemAsync(HttpStatusCode.NotFound, "official_exam_attempt.not_found");
    }

    [Fact]
    public async Task SubmitMockExam_OnAnOfficialExamAttempt_Returns404()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/mock-exams/{attempt.Id}/submission", UriKind.Relative), new SubmitMockExamRequest([]), Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "mock_exam.not_found");
    }

    [Fact]
    public async Task SubmitAnswer_OnOfficialExamAttempt_Returns422()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        var question = attempt.Questions[0];

        var response = await client.PostAsJsonAsync(
            new Uri($"/api/v1/quizzes/{attempt.Id}/answers", UriKind.Relative),
            new SubmitAnswerRequest(question.QuestionId, question.Options[0].Id),
            Ct);

        await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "mock_exam.answer_requires_submission");
    }

    [Fact]
    public async Task ListQuizzes_WithOfficialExamAttempt_ExcludesIt()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        await SubmitAsync(client, attempt.Id, Correct(official, 1));
        var unsubmitted = await StartAsync(client, official);

        var quizzes = await client.GetFromJsonAsync<List<QuizSummaryResponse>>(new Uri("/api/v1/quizzes", UriKind.Relative), Ct);

        quizzes.ShouldNotBeNull();
        quizzes.ShouldNotContain(q => q.Id == attempt.Id || q.Id == unsubmitted.Id);
    }

    [Fact]
    public async Task Submit_WithMistakes_DoesNotFeedTheMistakesReview()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        await SubmitAsync(client, attempt.Id, Wrong(official, 1), Wrong(official, 2));

        var review = await client.PostAsJsonAsync(
            new Uri("/api/v1/quizzes", UriKind.Relative),
            new CreateQuizRequest(content.Exam.Id, null, 10, MistakesOnly: true),
            Ct);

        await review.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.no_mistakes");
    }

    [Fact]
    public async Task Submit_AfterDeadlineAndGrace_IsMarkedLate()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));
        using var host = WithTime(time);
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = ApiFactory.CreateClientFor(host, NewUid());
        var attempt = await StartAsync(client, official);

        time.Advance(TimeSpan.FromMinutes(93));
        var body = await SubmitAsync(client, attempt.Id);

        body.Result.SubmittedLate.ShouldBeTrue();
    }

    [Fact]
    public async Task Submit_WithAForeignOptionOrQuestion_Returns422AndRecordsNothing()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        var foreign = content.ActiveQuestionsOf(content.Topic2).First();

        var foreignOption = await client.PostAsJsonAsync(
            SubmissionUri(attempt.Id), new SubmitMockExamRequest([new MockExamAnswer(official.Id(1), official.CorrectOption(2))]), Ct);
        var foreignQuestion = await client.PostAsJsonAsync(
            SubmissionUri(attempt.Id), new SubmitMockExamRequest([Correct(official, 1), new MockExamAnswer(foreign.Id, foreign.Options[0].Id)]), Ct);

        await foreignOption.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.foreign_option");
        await foreignQuestion.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity, "quiz.foreign_question");
        (await client.GetAsync(ResultUri(attempt.Id), Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Submit_WithRepeatedQuestion_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        var response = await client.PostAsJsonAsync(
            SubmissionUri(attempt.Id), new SubmitMockExamRequest([Correct(official, 1), Wrong(official, 1)]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Submit_WithMoreThan200Answers_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);
        var answers = Enumerable.Range(0, 201).Select(_ => new MockExamAnswer(Guid.NewGuid(), Guid.NewGuid())).ToList();

        var response = await client.PostAsJsonAsync(SubmissionUri(attempt.Id), new SubmitMockExamRequest(answers), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Submit_WithMissingAnswers_Returns400()
    {
        var content = await ContentSeeder.SeedAsync(factory.Services);
        var official = await ContentSeeder.SeedOfficialExamAsync(factory.Services, content);
        using var client = factory.CreateClientFor(NewUid());
        var attempt = await StartAsync(client, official);

        var response = await client.PostAsJsonAsync(SubmissionUri(attempt.Id), new { }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}