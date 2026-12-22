using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;
using PayLink.Application.Payments;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Rechecks uncertain biller outcomes at the configured 1, 5, and 15 minute intervals.</summary>
public sealed class UnknownPaymentRequeryJob(
    IServiceScopeFactory scopes,
    TimeProvider timeProvider,
    ILogger<UnknownPaymentRequeryJob> logger,
    TimeSpan[]? retryDelays = null) : BackgroundService
{
    private readonly TimeSpan[] _retryDelays = retryDelays ?? [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessDueAsync(stoppingToken);
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    public async Task ProcessDueAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        var registry = scope.ServiceProvider.GetRequiredService<IBillerAdapterRegistry>();
        var outcomeHandler = scope.ServiceProvider.GetRequiredService<ITopUpNetPaymentOutcomeHandler>();
        var due = await repository.ListDueForStatusRequeryAsync(timeProvider.GetUtcNow(), 100, cancellationToken);

        foreach (var item in due)
        {
            try
            {
                var adapter = registry.Find(item.AdapterKey);
                if (adapter is null)
                {
                    logger.LogWarning("No adapter is registered for an Unknown payment. AdapterKey={AdapterKey} PaymentReference={PaymentReference}", item.AdapterKey, item.PaymentReference);
                    await ScheduleNextAsync(repository, item.PaymentReference, cancellationToken);
                    continue;
                }
                var result = await adapter.GetPaymentStatusAsync(item.PaymentReference, cancellationToken);
                if (result.Outcome is BillerPaymentOutcome.Success or BillerPaymentOutcome.Failed)
                {
                    await outcomeHandler.ApplyFinalOutcomeOnceAsync(item.PaymentReference, result.Outcome, result.ReasonCode, cancellationToken);
                    continue;
                }

                await ScheduleNextAsync(repository, item.PaymentReference, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Status requery failed. PaymentReference={PaymentReference}", item.PaymentReference);
            }
        }
    }

    private async Task ScheduleNextAsync(IPaymentRepository repository, string reference, CancellationToken cancellationToken)
    {
        var payment = await repository.GetByReferenceAsync(reference, cancellationToken);
        if (payment is null)
        {
            return;
        }

        payment.RecordStatusRequery(timeProvider.GetUtcNow(), _retryDelays);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
