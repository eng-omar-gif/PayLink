using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Deduplicates callback receipts and delegates payment state changes to Payment Processing.</summary>
public sealed class TopUpNetCallbackService(
    IBillerCallbackInboxRepository inbox,
    IEnumerable<ITopUpNetPaymentOutcomeHandler> outcomeHandlers,
    TimeProvider timeProvider,
    ILogger<TopUpNetCallbackService> logger) : ITopUpNetCallbackService
{
    private readonly ITopUpNetPaymentOutcomeHandler? _outcomeHandler = ResolveHandler(outcomeHandlers);

    /// <inheritdoc />
    public async Task<TopUpNetCallbackResult> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken = default)
    {
        if (callback is null || string.IsNullOrWhiteSpace(callback.PaymentReference) || callback.PaymentReference.Trim().Length > 100)
        {
            return new(TopUpNetCallbackDisposition.Rejected, "A valid payment reference is required.");
        }

        if (callback.Status is null || !callback.Status.Equals("success", StringComparison.OrdinalIgnoreCase) && !callback.Status.Equals("failed", StringComparison.OrdinalIgnoreCase))
        {
            return new(TopUpNetCallbackDisposition.Rejected, "TopUpNet callback status must be success or failed.");
        }

        if (_outcomeHandler is null)
        {
            return new(TopUpNetCallbackDisposition.Unavailable, "Payment outcome processing is temporarily unavailable.");
        }

        var normalized = callback with { PaymentReference = callback.PaymentReference.Trim(), Status = callback.Status.ToLowerInvariant() };
        var key = SHA256.HashData(Encoding.UTF8.GetBytes($"TOPUPNET|{normalized.PaymentReference}|{normalized.Status}"));
        var registration = await inbox.RegisterAsync(normalized, key, timeProvider.GetUtcNow(), cancellationToken);
        if (registration == CallbackInboxRegistration.AlreadyProcessed)
        {
            logger.LogInformation("Duplicate TopUpNet callback ignored. PaymentReference={PaymentReference}", normalized.PaymentReference);
            return new(TopUpNetCallbackDisposition.DuplicateIgnored, "Duplicate callback was ignored.");
        }
        if (registration == CallbackInboxRegistration.PendingRetry)
        {
            logger.LogInformation("Retrying an unprocessed TopUpNet callback receipt. PaymentReference={PaymentReference}", normalized.PaymentReference);
        }

        var outcome = normalized.Status == "success" ? BillerPaymentOutcome.Success : BillerPaymentOutcome.Failed;
        var disposition = await _outcomeHandler.ApplyFinalOutcomeOnceAsync(normalized.PaymentReference, outcome, normalized.ReasonCode, cancellationToken);
        if (disposition == PaymentOutcomeHandlingDisposition.RetryRequired)
        {
            return new(TopUpNetCallbackDisposition.Unavailable, "Final outcome could not be committed yet; retry this callback.");
        }
        var result = disposition switch
        {
            PaymentOutcomeHandlingDisposition.Applied => new TopUpNetCallbackResult(TopUpNetCallbackDisposition.Applied, "Final biller outcome was applied."),
            PaymentOutcomeHandlingDisposition.Unmatched => new TopUpNetCallbackResult(TopUpNetCallbackDisposition.Unmatched, "No payment matched this reference."),
            _ => new TopUpNetCallbackResult(TopUpNetCallbackDisposition.DuplicateIgnored, "Payment already has a final outcome.")
        };
        if (result.Disposition == TopUpNetCallbackDisposition.Unmatched)
        {
            logger.LogWarning("Unmatched TopUpNet callback received. PaymentReference={PaymentReference}", normalized.PaymentReference);
        }
        else if (result.Disposition == TopUpNetCallbackDisposition.DuplicateIgnored)
        {
            logger.LogInformation("TopUpNet callback outcome was already final. PaymentReference={PaymentReference}", normalized.PaymentReference);
        }

        await inbox.MarkProcessedAsync(key, result.Disposition, timeProvider.GetUtcNow(), cancellationToken);
        return result;
    }

    private static ITopUpNetPaymentOutcomeHandler? ResolveHandler(IEnumerable<ITopUpNetPaymentOutcomeHandler> handlers)
    {
        var registered = handlers.ToArray();
        if (registered.Length > 1)
        {
            throw new InvalidOperationException("Register exactly one Payment Processing callback handler.");
        }

        return registered.SingleOrDefault();
    }
}
