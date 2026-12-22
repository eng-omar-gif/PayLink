using PayLink.Application.Common;
using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Domain.Payments;

namespace PayLink.Application.Payments;

/// <summary>Creates reviewed refunds separately from the completed payment's immutable lifecycle.</summary>
public sealed class RefundService(IPaymentRepository payments, IRefundRepository refunds, IWalletService wallets,
    TimeProvider timeProvider) : IRefundService
{
    public async Task<OperationResult<RefundRequestDto>> RequestAsync(Guid customerId, string paymentReference, CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty || string.IsNullOrWhiteSpace(paymentReference))
        {
            return OperationResult<RefundRequestDto>.Failure("invalid_request", "Customer and payment reference are required.");
        }

        var payment = await payments.GetByReferenceAsync(paymentReference.Trim(), cancellationToken);
        if (payment is null || payment.CustomerId != customerId)
        {
            return OperationResult<RefundRequestDto>.Failure("payment_not_found", "Completed payment was not found.");
        }
        if (payment.Status != PaymentState.Completed)
        {
            return OperationResult<RefundRequestDto>.Failure("payment_not_completed", "Only a completed payment can be submitted for refund review.");
        }

        var existing = await refunds.GetByPaymentIdAsync(payment.Id, cancellationToken);
        if (existing is not null)
        {
            return OperationResult<RefundRequestDto>.Success(Map(existing));
        }

        var request = new PaymentRefundRequest(Guid.NewGuid(), payment.Id, customerId, payment.Reference,
            payment.TotalAmount, timeProvider.GetUtcNow());
        refunds.Add(request);
        try
        {
            await refunds.SaveChangesAsync(cancellationToken);
            return OperationResult<RefundRequestDto>.Success(Map(request));
        }
        catch (PersistenceConflictException)
        {
            var concurrent = await refunds.GetByPaymentIdAsync(payment.Id, cancellationToken);
            return concurrent is null
                ? OperationResult<RefundRequestDto>.Failure("refund_request_conflict", "The refund request could not be recorded.")
                : OperationResult<RefundRequestDto>.Success(Map(concurrent));
        }
    }

    public async Task<OperationResult<RefundRequestDto>> ApproveAsync(Guid refundId, Guid reviewerId,
        string billerReversalReference, CancellationToken cancellationToken = default)
    {
        var refund = await refunds.GetByIdAsync(refundId, cancellationToken);
        if (refund is null) return OperationResult<RefundRequestDto>.Failure("refund_not_found", "Refund request was not found.");
        if (refund.Status != PaymentRefundStatus.Pending)
        {
            return refund.Status == PaymentRefundStatus.Approved
                ? OperationResult<RefundRequestDto>.Success(Map(refund))
                : OperationResult<RefundRequestDto>.Failure("refund_already_rejected", "This refund request was already rejected.");
        }

        try
        {
            refund.Approve(reviewerId, billerReversalReference, timeProvider.GetUtcNow());
        }
        catch (ArgumentException exception)
        {
            return OperationResult<RefundRequestDto>.Failure("biller_reversal_reference_required", exception.Message);
        }

        var credited = await wallets.CreditRefundAsync(refund.CustomerId, refund.Amount,
            $"REFUND-{refund.PaymentReference}", reviewerId, cancellationToken);
        if (!credited.Succeeded)
        {
            return OperationResult<RefundRequestDto>.Failure("refund_credit_pending", credited.Error ?? "Refund credit could not be recorded.");
        }

        await refunds.SaveChangesAsync(cancellationToken);
        return OperationResult<RefundRequestDto>.Success(Map(refund));
    }

    public async Task<OperationResult<RefundRequestDto>> RejectAsync(Guid refundId, Guid reviewerId, string reason,
        CancellationToken cancellationToken = default)
    {
        var refund = await refunds.GetByIdAsync(refundId, cancellationToken);
        if (refund is null) return OperationResult<RefundRequestDto>.Failure("refund_not_found", "Refund request was not found.");
        if (refund.Status != PaymentRefundStatus.Pending)
        {
            return refund.Status == PaymentRefundStatus.Rejected
                ? OperationResult<RefundRequestDto>.Success(Map(refund))
                : OperationResult<RefundRequestDto>.Failure("refund_already_approved", "An approved refund cannot be rejected.");
        }

        try
        {
            refund.Reject(reviewerId, reason, timeProvider.GetUtcNow());
            await refunds.SaveChangesAsync(cancellationToken);
            return OperationResult<RefundRequestDto>.Success(Map(refund));
        }
        catch (ArgumentException exception)
        {
            return OperationResult<RefundRequestDto>.Failure("refund_reason_required", exception.Message);
        }
    }

    public async Task<IReadOnlyList<RefundRequestDto>> ListPendingAsync(CancellationToken cancellationToken = default)
        => (await refunds.ListPendingAsync(cancellationToken)).Select(Map).ToArray();

    private static RefundRequestDto Map(PaymentRefundRequest request)
        => new(request.Id, request.PaymentReference, request.Amount, request.Status, request.DecisionReason,
            request.BillerReversalReference, request.CreatedAt, request.ReviewedAt);
}
