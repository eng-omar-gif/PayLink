using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Durable callback receipt used to suppress repeated TopUpNet events.</summary>
public sealed class BillerCallbackInboxRecord
{
    private BillerCallbackInboxRecord() { }

    /// <summary>Creates an unprocessed callback receipt.</summary>
    public BillerCallbackInboxRecord(Guid id, TopUpNetCallback callback, byte[] deduplicationKey, DateTimeOffset receivedAt)
    {
        Id = id;
        PaymentReference = callback.PaymentReference;
        Outcome = callback.Status;
        ReasonCode = callback.ReasonCode;
        DeduplicationKey = deduplicationKey;
        ReceivedAt = receivedAt;
        ProcessingDisposition = "Received";
    }

    /// <summary>Gets the receipt identifier.</summary>
    public Guid Id { get; private set; }
    /// <summary>Gets the correlated payment reference.</summary>
    public string PaymentReference { get; private set; } = string.Empty;
    /// <summary>Gets the normalized biller outcome.</summary>
    public string Outcome { get; private set; } = string.Empty;
    /// <summary>Gets the safe biller reason code, when supplied.</summary>
    public string? ReasonCode { get; private set; }
    /// <summary>Gets the stable callback deduplication key.</summary>
    public byte[] DeduplicationKey { get; private set; } = [];
    /// <summary>Gets the receive timestamp.</summary>
    public DateTimeOffset ReceivedAt { get; private set; }
    /// <summary>Gets the processing disposition.</summary>
    public string ProcessingDisposition { get; private set; } = string.Empty;
    /// <summary>Gets the process completion timestamp.</summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>Sets the final processing disposition and timestamp.</summary>
    public void MarkProcessed(TopUpNetCallbackDisposition disposition, DateTimeOffset processedAt)
    {
        ProcessingDisposition = disposition.ToString();
        ProcessedAt = processedAt;
    }
}
