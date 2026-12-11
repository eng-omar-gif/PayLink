namespace PayLink.Application.Integrations;

/// <summary>Standardized outcomes returned by every external biller adapter.</summary>
public enum BillerPaymentOutcome
{
    /// <summary>The biller definitively confirmed payment.</summary>
    Success,
    /// <summary>The biller definitively refused payment.</summary>
    Failed,
    /// <summary>The biller accepted an asynchronous request but has not finalized it.</summary>
    Pending,
    /// <summary>No final answer was obtained; Payment Processing must preserve its hold.</summary>
    Unknown
}

/// <summary>Protocol-neutral payment outcome from a biller integration.</summary>
/// <param name="Outcome">Normalized outcome.</param>
/// <param name="ReasonCode">Stable machine-readable failure or uncertainty code.</param>
/// <param name="CustomerMessage">Safe message suitable for customer-facing status.</param>
/// <param name="BillerTransactionReference">Optional biller-side reference.</param>
public sealed record BillerPaymentResult(BillerPaymentOutcome Outcome, string? ReasonCode = null, string? CustomerMessage = null, string? BillerTransactionReference = null);
