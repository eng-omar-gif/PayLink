namespace PayLink.Domain.Wallet;

/// <summary>Wallet identity and concurrency version. Financial balances are derived from its ledger.</summary>
public sealed class Wallet
{
    private Wallet() { }
    public Wallet(Guid id, Guid customerId, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty)
        {
            throw new ArgumentException("Wallet and owner IDs are required.");
        }

        Id = id;
        CustomerId = customerId;
        PublicIdentifier = WalletIdentifierGenerator.Create();
        Currency = "EGP";
        CreatedAt = createdAt;
    }
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string PublicIdentifier { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "EGP";
    public DateTimeOffset CreatedAt { get; private set; }
    public long Revision { get; private set; }
    public void AdvanceRevision() => Revision = checked(Revision + 1);
}
