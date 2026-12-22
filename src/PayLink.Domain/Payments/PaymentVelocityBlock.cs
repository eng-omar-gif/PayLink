namespace PayLink.Domain.Payments;

/// <summary>Temporary velocity restriction created by Payment Processing after excessive submissions.</summary>
public sealed class PaymentVelocityBlock
{
    private PaymentVelocityBlock() { }

    public PaymentVelocityBlock(Guid id, Guid customerId, DateTimeOffset startsAt, DateTimeOffset expiresAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty)
        {
            throw new ArgumentException("Block and customer identifiers are required.");
        }

        if (expiresAt <= startsAt)
        {
            throw new ArgumentException("Block expiry must follow its start.", nameof(expiresAt));
        }

        Id = id;
        CustomerId = customerId;
        StartsAt = startsAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
}
