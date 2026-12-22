using PayLink.Application.Common;
using PayLink.Application.Integrations;
using PayLink.Application.Payments;
using PayLink.Domain.Payments;

namespace PayLink.Application.Notifications;

/// <summary>
/// Wraps the payment service so every outcome is published as an event, without any change to PaymentService itself.
/// Publishing is fire-and-forget: if it fails, the payment result the customer receives is unchanged.
/// </summary>
public sealed class EventPublishingPaymentService(IPaymentService inner, IPaymentEventPublisher publisher, TimeProvider timeProvider,
    IPaymentRepository? payments = null) : IPaymentService
{
    public Task<OperationResult<BillInquiryResult>> InquireAsync(BillInquiryRequest request, CancellationToken cancellationToken = default)
        => inner.InquireAsync(request, cancellationToken);

    public async Task<OperationResult<PaymentResult>> ExecuteAsync(ExecutePaymentRequest request, CancellationToken cancellationToken = default)
    {
        var result = await inner.ExecuteAsync(request, cancellationToken);
        if (result.Succeeded && result.Value is { } payment)
        {
            PaymentEventMapper.TryPublish(publisher, request.CustomerId, payment.PaymentReference, payment.Status, payment.TotalAmount, payment.FailureReason, timeProvider.GetUtcNow());
        }

        return result;
    }

    public async Task<OperationResult<PaymentResult>> ApprovePaymentAsync(string paymentReference, Guid administratorId, CancellationToken cancellationToken = default)
    {
        var result = await inner.ApprovePaymentAsync(paymentReference, administratorId, cancellationToken);
        if (result.Succeeded && result.Value is { } payment)
        {
            PaymentEventMapper.TryPublish(publisher, await GetCustomerIdAsync(payment.PaymentId, cancellationToken), payment.PaymentReference, payment.Status, payment.TotalAmount, payment.FailureReason, timeProvider.GetUtcNow());
        }

        return result;
    }

    public async Task<OperationResult<PaymentResult>> RejectPaymentAsync(string paymentReference, Guid administratorId, string reason, CancellationToken cancellationToken = default)
    {
        var result = await inner.RejectPaymentAsync(paymentReference, administratorId, reason, cancellationToken);
        if (result.Succeeded && result.Value is { } payment)
        {
            PaymentEventMapper.TryPublish(publisher, await GetCustomerIdAsync(payment.PaymentId, cancellationToken), payment.PaymentReference, payment.Status, payment.TotalAmount, payment.FailureReason, timeProvider.GetUtcNow());
        }

        return result;
    }

    public Task<PaymentDetails?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
        => inner.GetByReferenceAsync(paymentReference, cancellationToken);

    private async Task<Guid> GetCustomerIdAsync(Guid paymentId, CancellationToken cancellationToken)
        => payments is null ? Guid.Empty : (await payments.GetPaymentAsync(paymentId, cancellationToken))?.CustomerId ?? Guid.Empty;
}

/// <summary>
/// Wraps the handler that applies final biller outcomes (TopUpNet callbacks, reconciliation) so those outcomes are published too.
/// </summary>
public sealed class EventPublishingOutcomeHandler(ITopUpNetPaymentOutcomeHandler inner, IPaymentRepository payments,
    IPaymentEventPublisher publisher, TimeProvider timeProvider) : ITopUpNetPaymentOutcomeHandler
{
    public async Task<PaymentOutcomeHandlingDisposition> ApplyFinalOutcomeOnceAsync(string paymentReference, BillerPaymentOutcome outcome, string? reasonCode, CancellationToken cancellationToken)
    {
        var disposition = await inner.ApplyFinalOutcomeOnceAsync(paymentReference, outcome, reasonCode, cancellationToken);
        if (disposition != PaymentOutcomeHandlingDisposition.Applied)
        {
            return disposition;
        }

        try
        {
            var payment = await payments.GetByReferenceAsync(paymentReference, cancellationToken);
            if (payment is not null)
            {
                PaymentEventMapper.TryPublish(publisher, payment.CustomerId, payment.Reference, payment.Status, payment.TotalAmount, payment.FailureReason, timeProvider.GetUtcNow());
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The outcome is already applied. A lost notification must not turn that into an error.
        }

        return disposition;
    }
}

/// <summary>Maps a payment state to the event customers care about. States such as Rejected or FundsHeld publish nothing.</summary>
public static class PaymentEventMapper
{
    public static PaymentOutcomeKind? KindFor(PaymentState state) => state switch
    {
        PaymentState.Completed => PaymentOutcomeKind.Completed,
        PaymentState.Failed or PaymentState.Rejected or PaymentState.Refunded => PaymentOutcomeKind.Failed,
        PaymentState.Unknown or PaymentState.SentToBiller => PaymentOutcomeKind.Processing,
        _ => null
    };

    public static void TryPublish(IPaymentEventPublisher publisher, Guid customerId, string reference, PaymentState state,
        decimal total, string? reason, DateTimeOffset at)
    {
        if (KindFor(state) is not { } kind)
        {
            return;
        }

        try
        {
            publisher.Publish(new PaymentOutcomeEvent(reference, customerId, kind, total, reason, at));
        }
        catch (Exception)
        {
            // Publishing is best effort by design.
        }
    }
}
