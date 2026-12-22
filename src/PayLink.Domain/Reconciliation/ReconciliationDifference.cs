namespace PayLink.Domain.Reconciliation;

public enum DifferenceKind
{
    /// <summary>PayLink shows a payment the biller's file does not list.</summary>
    MissingAtBiller,
    /// <summary>The biller's file lists a payment PayLink does not have.</summary>
    MissingAtPayLink,
    /// <summary>PayLink and the biller disagree on whether the payment succeeded.</summary>
    StatusMismatch,
    /// <summary>Both list the payment but with different amounts.</summary>
    AmountMismatch
}

public enum ReviewStatus
{
    Open,
    Reviewed
}

/// <summary>A mismatch between PayLink and the biller's settlement file, kept for support to review.</summary>
public sealed class ReconciliationDifference
{
    private ReconciliationDifference() { }

    public ReconciliationDifference(Guid id, Guid billerId, string billerCode, DateOnly businessDate, DifferenceKind kind,
        string paymentReference, Guid? paymentId, string? payLinkStatus, decimal? payLinkAmount,
        string? settlementStatus, decimal? settlementAmount, string detail, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || billerId == Guid.Empty)
        {
            throw new ArgumentException("Difference and biller identifiers are required.");
        }

        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            throw new ArgumentException("A payment reference is required.", nameof(paymentReference));
        }

        Id = id;
        BillerId = billerId;
        BillerCode = billerCode;
        BusinessDate = businessDate;
        Kind = kind;
        PaymentReference = paymentReference.Trim();
        PaymentId = paymentId;
        PayLinkStatus = payLinkStatus;
        PayLinkAmount = payLinkAmount;
        SettlementStatus = settlementStatus;
        SettlementAmount = settlementAmount;
        Detail = detail;
        ReviewStatus = ReviewStatus.Open;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid BillerId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public DateOnly BusinessDate { get; private set; }
    public DifferenceKind Kind { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public Guid? PaymentId { get; private set; }
    public string? PayLinkStatus { get; private set; }
    public decimal? PayLinkAmount { get; private set; }
    public string? SettlementStatus { get; private set; }
    public decimal? SettlementAmount { get; private set; }
    public string Detail { get; private set; } = string.Empty;
    public ReviewStatus ReviewStatus { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public Guid? ReviewedBy { get; private set; }

    /// <summary>Support marks the difference as looked at. Doing it twice changes nothing.</summary>
    public void MarkReviewed(Guid reviewerId, DateTimeOffset at)
    {
        if (reviewerId == Guid.Empty)
        {
            throw new ArgumentException("A reviewer is required.", nameof(reviewerId));
        }

        if (ReviewStatus == ReviewStatus.Reviewed)
        {
            return;
        }

        ReviewStatus = ReviewStatus.Reviewed;
        ReviewedAt = at;
        ReviewedBy = reviewerId;
    }
}
