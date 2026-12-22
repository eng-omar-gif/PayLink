namespace PayLink.Application.Integrations;

/// <summary>Validated TopUpNet final result correlated to the original payment reference.</summary>
/// <param name="PaymentReference">PayLink's unique reference.</param>
/// <param name="Status">Final TopUpNet status: success or failed.</param>
/// <param name="ReasonCode">Optional biller failure code.</param>
public sealed record TopUpNetCallback(string PaymentReference, string Status, string? ReasonCode = null);

/// <summary>How the integration callback boundary handled an incoming result.</summary>
public enum TopUpNetCallbackDisposition { Applied, DuplicateIgnored, Unmatched, Rejected, Unavailable }

/// <summary>Result returned by callback ingestion.</summary>
/// <param name="Disposition">Normalized callback handling disposition.</param>
/// <param name="Message">Safe processing description.</param>
public sealed record TopUpNetCallbackResult(TopUpNetCallbackDisposition Disposition, string Message);

/// <summary>Receives TopUpNet callbacks, deduplicates events, and forwards final outcomes to Payment Processing.</summary>
public interface ITopUpNetCallbackService
{
    /// <summary>Processes one final callback without creating payments or changing wallet balances directly.</summary>
    /// <param name="callback">TopUpNet callback payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Applied, ignored duplicate, unmatched, rejected, or unavailable result.</returns>
    Task<TopUpNetCallbackResult> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken = default);
}

/// <summary>Outcome states returned by the Payment Processing callback handler.</summary>
public enum PaymentOutcomeHandlingDisposition { Applied, AlreadyFinal, Unmatched, RetryRequired }

/// <summary>Contract owned by Payment Processing for correlated, once-only final outcome application.</summary>
public interface ITopUpNetPaymentOutcomeHandler
{
    /// <summary>Finds the existing payment by reference and applies the permitted final state transition once.</summary>
    /// <param name="paymentReference">Original payment reference.</param>
    /// <param name="outcome">Final Success or Failed biller outcome.</param>
    /// <param name="reasonCode">Optional biller reason code.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Applied, already final, or unmatched. Implementations must not create payments for unmatched references.</returns>
    Task<PaymentOutcomeHandlingDisposition> ApplyFinalOutcomeOnceAsync(string paymentReference, BillerPaymentOutcome outcome, string? reasonCode, CancellationToken cancellationToken);
}

/// <summary>Callback inbox persistence boundary for durable duplicate suppression.</summary>
public interface IBillerCallbackInboxRepository
{
    /// <summary>Persists an event if its biller/reference/outcome deduplication key is new.</summary>
    /// <param name="callback">Callback to record.</param>
    /// <param name="deduplicationKey">SHA-256 key for stable callback identity.</param>
    /// <param name="receivedAt">UTC receive timestamp.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>True if a new callback record was created.</returns>
    Task<CallbackInboxRegistration> RegisterAsync(TopUpNetCallback callback, byte[] deduplicationKey, DateTimeOffset receivedAt, CancellationToken cancellationToken);
    /// <summary>Records callback processing disposition.</summary>
    /// <param name="deduplicationKey">Callback deduplication key.</param>
    /// <param name="disposition">Final processing disposition.</param>
    /// <param name="processedAt">UTC completion timestamp.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    Task MarkProcessedAsync(byte[] deduplicationKey, TopUpNetCallbackDisposition disposition, DateTimeOffset processedAt, CancellationToken cancellationToken);
}

/// <summary>Registration state for a callback receipt.</summary>
public enum CallbackInboxRegistration { New, PendingRetry, AlreadyProcessed }
