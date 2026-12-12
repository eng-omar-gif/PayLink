namespace PayLink.Domain.Payments;

/// <summary>Persisted lifecycle states for a bill payment.</summary>
public enum PaymentState
{
    Initiated,
    FundsHeld,
    SentToBiller,
    Unknown,
    Completed,
    Failed,
    Rejected,
    Refunded,
}
