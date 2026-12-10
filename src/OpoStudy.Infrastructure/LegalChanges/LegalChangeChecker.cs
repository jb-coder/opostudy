using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OpoStudy.Domain.Common;
using OpoStudy.Domain.LegalNorms;
using OpoStudy.Domain.Questions;
using OpoStudy.Infrastructure.Persistence;

namespace OpoStudy.Infrastructure.LegalChanges;

/// <summary>What a run of <see cref="LegalChangeChecker"/> did.</summary>
public sealed record LegalChangeRunResult(int NormsChecked, int Requests, int QuestionsMarked);

/// <summary>
/// Compares the modification dates of the BOE norms cited by the questions with the ones stored and flags the questions
/// whose article changed (<see cref="Question.SourceChangedOn"/>). The first check of a norm only stores the baseline.
/// </summary>
public sealed partial class LegalChangeChecker(
    OpoStudyDbContext db,
    IBoeLegislationClient boe,
    TimeProvider time,
    IOptions<LegalChangesOptions> options,
    ILogger<LegalChangeChecker> logger)
{
    private sealed record CitedQuestion(Guid Id, string? BlockId);

    public async Task<LegalChangeRunResult> RunAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var cited = await LoadCitedQuestionsAsync(cancellationToken);
        var norms = await LoadNormsAsync(cited.Keys, cancellationToken);

        var now = time.GetUtcNow();
        var recheckLimit = now - settings.MinRecheckAge;

        // Never checked first, then the oldest check.
        var queue = cited.Keys
            .Select(id => (Id: id, CheckedAt: norms.TryGetValue(id, out var n) ? n.CheckedAt : null))
            .Where(x => x.CheckedAt is null || x.CheckedAt <= recheckLimit)
            .OrderBy(x => x.CheckedAt is not null)
            .ThenBy(x => x.CheckedAt)
            .ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.Id)
            .ToList();

        var requests = 0;
        var checkedNorms = 0;
        var marked = 0;

        async Task<T> CallAsync<T>(Func<Task<T>> call)
        {
            if (requests >= settings.MaxRequestsPerRun)
            {
                throw new RequestLimitReachedException();
            }

            if (requests > 0 && settings.RequestDelay > TimeSpan.Zero)
            {
                await Task.Delay(settings.RequestDelay, time, cancellationToken);
            }

            requests++;
            return await call();
        }

        foreach (var normId in queue)
        {
            try
            {
                var updatedAt = await CallAsync(() => boe.GetMetadataAsync(normId, cancellationToken));
                var exists = norms.TryGetValue(normId, out var norm);
                if (exists && norm!.UpdatedAt == updatedAt)
                {
                    norm.MarkChecked(updatedAt, now);
                    await db.SaveChangesAsync(cancellationToken);
                    checkedNorms++;
                    continue;
                }

                var blocks = await CallAsync(() => boe.GetIndexAsync(normId, cancellationToken));
                if (norm is null)
                {
                    norm = LegalNorm.Create(normId);
                    db.LegalNorms.Add(norm);
                    norms[normId] = norm;
                }

                var changes = norm.ApplyIndex(updatedAt, blocks, now);
                var normMarked = changes.Count == 0 ? 0 : await MarkQuestionsAsync(cited[normId], changes, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                checkedNorms++;
                marked += normMarked;

                var indexed = blocks.Select(b => b.BlockId).ToHashSet(StringComparer.Ordinal);
                var missing = cited[normId]
                    .Select(c => c.BlockId)
                    .Where(b => b is not null && !indexed.Contains(b))
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .ToList();
                if (missing.Count > 0)
                {
                    LogBlocksNotFound(logger, normId, string.Join(", ", missing));
                }

                if (changes.Count > 0)
                {
                    var blockIds = string.Join(", ", changes.Select(c => c.BlockId));
                    LogNormChanged(logger, normId, blockIds, normMarked);
                }
            }
            catch (RequestLimitReachedException)
            {
                LogRequestLimit(logger, settings.MaxRequestsPerRun);
                break;
            }
            catch (BoeApiException ex) when (ex.IsThrottling)
            {
                LogThrottled(logger, normId, ex.StatusCode);
                break;
            }
            catch (Exception ex) when (ex is BoeApiException or DomainRuleException or DbUpdateException)
            {
                LogNormFailed(logger, ex, normId);
                if (ex is not BoeApiException)
                {
                    // Discard the half-applied changes of this norm and reload the others, which the clear detaches.
                    db.ChangeTracker.Clear();
                    norms = await LoadNormsAsync(cited.Keys, cancellationToken);
                }
            }
        }

        LogRunFinished(logger, checkedNorms, requests, marked);
        return new LegalChangeRunResult(checkedNorms, requests, marked);
    }

    private Task<Dictionary<string, LegalNorm>> LoadNormsAsync(IEnumerable<string> normIds, CancellationToken cancellationToken)
    {
        var ids = normIds.ToList();
        return db.LegalNorms
            .Include(n => n.Blocks)
            .Where(n => ids.Contains(n.Id))
            .ToDictionaryAsync(n => n.Id, cancellationToken);
    }

    private async Task<Dictionary<string, List<CitedQuestion>>> LoadCitedQuestionsAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Questions
            .AsNoTracking()
            .Where(q => q.IsActive && q.SourceUrl != null && q.SourceUrl.StartsWith("https://www.boe.es/"))
            .Select(q => new { q.Id, q.SourceUrl })
            .ToListAsync(cancellationToken);

        var cited = new Dictionary<string, List<CitedQuestion>>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (!SourceUrlPolicy.TryParseBoeSource(row.SourceUrl, out var normId, out var blockId))
            {
                continue;
            }

            if (!cited.TryGetValue(normId, out var list))
            {
                cited[normId] = list = [];
            }

            list.Add(new CitedQuestion(row.Id, blockId));
        }

        return cited;
    }

    private async Task<int> MarkQuestionsAsync(
        List<CitedQuestion> citedQuestions,
        IReadOnlyList<LegalNormBlockChange> changes,
        CancellationToken cancellationToken)
    {
        var ids = citedQuestions.Select(c => c.Id).ToList();
        var questions = await db.Questions.Where(q => ids.Contains(q.Id)).ToDictionaryAsync(q => q.Id, cancellationToken);
        var latest = changes.Max(c => c.UpdatedOn);
        var datesByBlock = changes.ToDictionary(c => c.BlockId, c => c.UpdatedOn, StringComparer.Ordinal);

        var marked = 0;
        foreach (var cited in citedQuestions)
        {
            if (!questions.TryGetValue(cited.Id, out var question))
            {
                continue;
            }

            DateOnly? changedOn = cited.BlockId is null
                ? latest
                : datesByBlock.TryGetValue(cited.BlockId, out var date) ? date : null;
            if (changedOn is { } d && question.MarkSourceChanged(d))
            {
                marked++;
            }
        }

        return marked;
    }

    private sealed class RequestLimitReachedException : Exception;

    [LoggerMessage(Level = LogLevel.Information, Message = "Legal norm {NormId} changed (blocks: {Blocks}); {Marked} questions flagged for review")]
    private static partial void LogNormChanged(ILogger logger, string normId, string blocks, int marked);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking legal norm {NormId} failed; it will be retried in the next run")]
    private static partial void LogNormFailed(ILogger logger, Exception exception, string normId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Legal norm {NormId}: cited blocks not found in the BOE index: {Blocks}")]
    private static partial void LogBlocksNotFound(ILogger logger, string normId, string blocks);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The BOE answered {StatusCode} for {NormId}; stopping this run")]
    private static partial void LogThrottled(ILogger logger, string normId, System.Net.HttpStatusCode? statusCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request limit ({Max}) reached; the remaining norms wait for the next run")]
    private static partial void LogRequestLimit(ILogger logger, int max);

    [LoggerMessage(Level = LogLevel.Information, Message = "Legal changes check finished: {Norms} norms checked, {Requests} requests, {Marked} questions flagged")]
    private static partial void LogRunFinished(ILogger logger, int norms, int requests, int marked);
}