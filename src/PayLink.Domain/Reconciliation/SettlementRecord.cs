namespace PayLink.Domain.Reconciliation;

/// <summary>One parsed line of a biller settlement file: the PayLink payment reference, the bill amount the biller settled, and its status.</summary>
public sealed record SettlementRecord(string PaymentReference, decimal Amount, string Status)
{
    public bool IsPaid => string.Equals(Status, "PAID", StringComparison.OrdinalIgnoreCase);
    public bool IsFailed => string.Equals(Status, "FAILED", StringComparison.OrdinalIgnoreCase);
}
