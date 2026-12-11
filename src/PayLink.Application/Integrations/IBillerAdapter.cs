namespace PayLink.Application.Integrations;

/// <summary>Common protocol-neutral boundary for submitting and checking biller payments.</summary>
public interface IBillerAdapter
{
    /// <summary>Gets the configuration key that selects this adapter.</summary>
    string AdapterKey { get; }

    /// <summary>Submits a payment once using its immutable PayLink reference.</summary>
    /// <param name="request">Validated principal and customer inputs.</param>
    /// <param name="cancellationToken">Cancellation requested by the calling operation.</param>
    /// <returns>A normalized outcome; elapsed request timeout is reported as Unknown.</returns>
    Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks the status of an already submitted payment without resubmitting it.</summary>
    /// <param name="paymentReference">Original PayLink payment reference.</param>
    /// <param name="cancellationToken">Cancellation requested by the calling operation.</param>
    /// <returns>A normalized outcome; Pending means the biller still has no final result.</returns>
    Task<BillerPaymentResult> GetPaymentStatusAsync(string paymentReference, CancellationToken cancellationToken = default);
}
