namespace PayLink.Domain.Wallet;

/// <summary>Append-only signed balance deltas; summing deltas yields the wallet's balances.</summary>
public sealed class LedgerEntry
{
    private LedgerEntry() { }
    public LedgerEntry(Guid id, Guid walletId, LedgerEntryType type, string reference, decimal availableDelta,
        decimal heldDelta, string description, Guid actorId, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || walletId == Guid.Empty)
        {
            throw new ArgumentException("Entry and wallet IDs are required.");
        }

        if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 100)
        {
            throw new ArgumentException("A reference of at most 100 characters is required.", nameof(reference));
        }

        if (availableDelta == 0m && heldDelta == 0m)
        {
            throw new ArgumentException("A ledger entry must change a balance.");
        }

        if (decimal.Round(availableDelta, 2) != availableDelta || decimal.Round(heldDelta, 2) != heldDelta)
        {
            throw new ArgumentException("EGP amounts must have at most two decimal places.");
        }

        if (actorId == Guid.Empty)
        {
            throw new ArgumentException("Actor ID is required.", nameof(actorId));
        }

        Id = id;
        WalletId = walletId;
        Type = type;
        Reference = reference.Trim();
        AvailableDelta = availableDelta;
        HeldDelta = heldDelta;
        Description = string.IsNullOrWhiteSpace(description) ? type.ToString() : description.Trim();
        ActorId = actorId;
        CreatedAt = createdAt;
    }
    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public LedgerEntryType Type { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public decimal AvailableDelta { get; private set; }
    public decimal HeldDelta { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid ActorId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
