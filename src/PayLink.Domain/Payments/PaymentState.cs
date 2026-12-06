namespace PayLink.Domain.Payments;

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
