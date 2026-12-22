namespace PayLink.Domain.Payments;

/// <summary>Durable binding between a scoped operation key and its request/result.</summary>
public sealed class IdempotencyRecord
{
    private IdempotencyRecord() { }

    public IdempotencyRecord(Guid id, Guid customerId, string operationType, string key,
        string requestFingerprint, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty)
        {
            throw new ArgumentException("Id and customer are required.");
        }

        Id = id;
        CustomerId = customerId;
        OperationType = Required(operationType, nameof(operationType), 30);
        Key = Required(key, nameof(key), 100);
        RequestFingerprint = Required(requestFingerprint, nameof(requestFingerprint), 128);
        CreatedAt = createdAt;
        Status = IdempotencyStatus.Processing;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string OperationType { get; private set; } = string.Empty;
    public string Key { get; private set; } = string.Empty;
    public string RequestFingerprint { get; private set; } = string.Empty;
    public Guid? PaymentId { get; private set; }
    public string? OriginalResult { get; private set; }
    public IdempotencyStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public bool Matches(string fingerprint) => string.Equals(RequestFingerprint, fingerprint, StringComparison.Ordinal);

    public void AssociatePayment(Guid paymentId)
    {
        if (paymentId == Guid.Empty)
        {
            throw new ArgumentException("Payment id is required.", nameof(paymentId));
        }

        if (PaymentId.HasValue && PaymentId != paymentId)
        {
            throw new InvalidOperationException("Idempotency key is already associated with another payment.");
        }

        PaymentId = paymentId;
    }

    public void RecordResult(string result, IdempotencyStatus status, DateTimeOffset at)
    {
        OriginalResult = Required(result, nameof(result), 4000);
        Status = status;
        CompletedAt = at;
    }

    private static string Required(string value, string name, int max)
        => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim() : throw new ArgumentException($"{name} is required and must not exceed {max} characters.", name);
}

public enum IdempotencyStatus { Processing, Completed, Rejected, Failed }
