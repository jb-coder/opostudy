using Microsoft.Extensions.Options;

using OpoStudy.Infrastructure.MockExams;

namespace OpoStudy.Worker;

/// <summary>Deletes the abandoned mock exams at startup and then every <see cref="MockExamCleanupOptions.Interval"/>.</summary>
internal sealed partial class MockExamCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<MockExamCleanupOptions> options,
    ILogger<MockExamCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger, options.Value.Interval, options.Value.Retention);

        using var timer = new PeriodicTimer(options.Value.Interval);
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var cleaner = scope.ServiceProvider.GetRequiredService<AbandonedMockExamCleaner>();
                var deleted = await cleaner.DeleteExpiredAsync(stoppingToken);
                if (deleted > 0)
                {
                    LogDeleted(logger, deleted);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
#pragma warning disable CA1031 // The loop must survive any unexpected error (database down, bug): it is logged and the next run retries.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogUnexpectedError(logger, ex);
            }
        }
        while (await WaitForNextTickAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitForNextTickAsync(PeriodicTimer timer, CancellationToken cancellationToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Mock exam cleanup started (every {Interval}, retention {Retention})")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval, TimeSpan retention);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted {Count} abandoned mock exams")]
    private static partial void LogDeleted(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected error cleaning up abandoned mock exams")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception);
}
