using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PayLink.Application.Reconciliation;

namespace PayLink.Infrastructure.Reconciliation;

/// <summary>The daily reconciliation: every night after the Cairo cut-off it reconciles yesterday's settlement files.</summary>
public sealed class NightlyReconciliationJob(IServiceScopeFactory scopes, TimeProvider timeProvider, ILogger<NightlyReconciliationJob> logger, int hourCairo = 2) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeUntilNextRun(timeProvider.GetUtcNow()), timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                var day = ReconciliationService.CairoDate(timeProvider.GetUtcNow()).AddDays(-1);
                using var scope = scopes.CreateScope();
                var items = await scope.ServiceProvider.GetRequiredService<IReconciliationService>().RunDailyAsync(day, stoppingToken);
                foreach (var item in items)
                {
                    logger.LogInformation("Reconciliation {Biller} {Day}: {Outcome}", item.BillerCode, day,
                        item.Result.Succeeded ? $"{item.Result.Value!.DifferencesFound} differences" : item.Result.ErrorCode);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "The nightly reconciliation failed.");
            }
        }
    }

    internal TimeSpan TimeUntilNextRun(DateTimeOffset now)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }
        var local = TimeZoneInfo.ConvertTime(now, zone);
        var next = new DateTimeOffset(local.Year, local.Month, local.Day, hourCairo, 0, 0, local.Offset);
        if (next <= local)
        {
            next = next.AddDays(1);
        }

        return next - local + TimeSpan.FromSeconds(1);
    }
}
