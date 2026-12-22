namespace PayLink.Domain.Payments;

/// <summary>Defines the only permitted transitions in the payment lifecycle.</summary>
public static class PaymentStateMachine
{
    /// <summary>Returns whether a transition is permitted by BR-16.</summary>
    public static bool CanTransition(PaymentState current, PaymentState next) => (current, next) switch
    {
        (PaymentState.Initiated, PaymentState.FundsHeld or PaymentState.Rejected) => true,
        (PaymentState.FundsHeld, PaymentState.SentToBiller or PaymentState.Failed) => true,
        (PaymentState.Failed, PaymentState.Refunded) => true,
        (PaymentState.SentToBiller, PaymentState.Completed or PaymentState.Failed or PaymentState.Unknown) => true,
        (PaymentState.Unknown, PaymentState.Completed or PaymentState.Failed) => true,
        _ => false
    };

    /// <summary>Throws when a requested state transition is not permitted.</summary>
    public static void EnsureTransition(PaymentState current, PaymentState next)
    {
        if (!CanTransition(current, next))
        {
            throw new InvalidOperationException($"Payment cannot transition from {current} to {next}.");
        }
    }
}
