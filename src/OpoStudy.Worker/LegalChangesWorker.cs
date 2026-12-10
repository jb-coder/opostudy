using Microsoft.Extensions.Options;

using OpoStudy.Infrastructure.LegalChanges;

namespace OpoStudy.Worker;

/// <summary>Checks the BOE for changes in the norms cited by the questions at startup and then every <see cref="LegalChangesOptions.Interval"/>.</summary>
internal sealed partial class LegalChangesWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<LegalChangesOptions> options,
    ILogger<LegalChangesWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        LogStarted(logger, options.Value.Interval);

        using var timer = new PeriodicTimer(options.Value.Interval);
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var checker = scope.ServiceProvider.GetRequiredService<LegalChangeChecker>();
                await checker.RunAsync(stoppingToken);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Legal changes check is disabled")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Legal changes check started (every {Interval})")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected error checking legal changes")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception);
}
