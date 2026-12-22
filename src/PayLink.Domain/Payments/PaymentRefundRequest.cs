namespace PayLink.Domain.Payments;

public enum PaymentRefundStatus { Pending, Approved, Rejected }

/// <summary>Tracks a support-reviewed refund separately from the immutable completed payment.</summary>
public sealed class PaymentRefundRequest
{
    private PaymentRefundRequest() { }

    public PaymentRefundRequest(Guid id, Guid paymentId, Guid customerId, string paymentReference,
        decimal amount, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || paymentId == Guid.Empty || customerId == Guid.Empty
            || string.IsNullOrWhiteSpace(paymentReference) || amount <= 0m || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("A valid payment, customer, reference, and positive EGP refund amount are required.");
        }

        Id = id;
        PaymentId = paymentId;
        CustomerId = customerId;
        PaymentReference = paymentReference;
        Amount = amount;
        CreatedAt = createdAt;
        Status = PaymentRefundStatus.Pending;
    }

    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public PaymentRefundStatus Status { get; private set; }
    public string? DecisionReason { get; private set; }
    public string? BillerReversalReference { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    public void Approve(Guid reviewerId, string reversalReference, DateTimeOffset at)
    {
        EnsurePending(reviewerId, at);
        if (string.IsNullOrWhiteSpace(reversalReference) || reversalReference.Trim().Length > 100)
        {
            throw new ArgumentException("A confirmed biller reversal reference is required.", nameof(reversalReference));
        }

        Status = PaymentRefundStatus.Approved;
        BillerReversalReference = reversalReference.Trim();
        ReviewedBy = reviewerId;
        ReviewedAt = at;
    }

    public void Reject(Guid reviewerId, string reason, DateTimeOffset at)
    {
        EnsurePending(reviewerId, at);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 300)
        {
            throw new ArgumentException("A refund refusal reason is required.", nameof(reason));
        }

        Status = PaymentRefundStatus.Rejected;
        DecisionReason = reason.Trim();
        ReviewedBy = reviewerId;
        ReviewedAt = at;
    }

    private void EnsurePending(Guid reviewerId, DateTimeOffset at)
    {
        if (reviewerId == Guid.Empty || Status != PaymentRefundStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending refund can be reviewed by an identified staff member.");
        }

        if (at < CreatedAt)
        {
            throw new ArgumentOutOfRangeException(nameof(at));
        }
    }
}
