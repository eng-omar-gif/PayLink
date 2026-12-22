namespace PayLink.Domain.Wallet;

/// <summary>A payment's reserved principal plus fee. Unknown payments keep this hold active.</summary>
public sealed class FundHold
{
    private FundHold() { }
    public FundHold(Guid id, Guid walletId, string paymentReference, decimal amount, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || walletId == Guid.Empty)
        {
            throw new ArgumentException("Hold and wallet IDs are required.");
        }

        if (string.IsNullOrWhiteSpace(paymentReference) || paymentReference.Trim().Length > 100)
        {
            throw new ArgumentException("Payment reference is required.", nameof(paymentReference));
        }

        if (amount <= 0m || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Hold must be positive EGP with at most two decimal places.");
        }

        Id = id;
        WalletId = walletId;
        PaymentReference = paymentReference.Trim();
        Amount = amount;
        CreatedAt = createdAt;
        Status = HoldStatus.Active;
    }
    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public HoldStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public void Capture(DateTimeOffset at)
    {
        if (Status != HoldStatus.Active)
        {
            throw new InvalidOperationException($"Only an active hold can be captured (current status: {Status}).");
        }

        Status = HoldStatus.Captured;
        ResolvedAt = at;
    }
    public void Release(DateTimeOffset at)
    {
        if (Status != HoldStatus.Active)
        {
            throw new InvalidOperationException($"Only an active hold can be released (current status: {Status}).");
        }

        Status = HoldStatus.Released;
        ResolvedAt = at;
    }
}
