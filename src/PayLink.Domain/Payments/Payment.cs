namespace PayLink.Domain.Payments;

/// <summary>A bill payment and its immutable financial snapshot.</summary>
public sealed class Payment
{
    private readonly List<PaymentStateChange> _history = [];

    private Payment() { }

    /// <summary>Creates an initiated payment. Monetary values must use EGP precision.</summary>
    public Payment(Guid id, string reference, Guid customerId, Guid billerId, Guid serviceId,
        decimal principalAmount, decimal feeAmount, string currency, DateTimeOffset createdAt,
        Guid? agentId = null, Guid? quoteId = null, string? idempotencyKey = null)
    {
        if (id == Guid.Empty || customerId == Guid.Empty || billerId == Guid.Empty || serviceId == Guid.Empty)
        {
            throw new ArgumentException("Payment and related identifiers are required.");
        }

        if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 100)
        {
            throw new ArgumentException("A payment reference of at most 100 characters is required.", nameof(reference));
        }

        ValidateMoney(principalAmount, nameof(principalAmount), allowZero: false);
        ValidateMoney(feeAmount, nameof(feeAmount), allowZero: true);
        if (!string.Equals(currency, "EGP", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("PayLink payments must use EGP.", nameof(currency));
        }

        Id = id;
        Reference = reference.Trim();
        CustomerId = customerId;
        BillerId = billerId;
        ServiceId = serviceId;
        AgentId = agentId;
        QuoteId = quoteId;
        IdempotencyKey = idempotencyKey;
        PrincipalAmount = principalAmount;
        FeeAmount = feeAmount;
        TotalAmount = checked(principalAmount + feeAmount);
        Currency = "EGP";
        Status = PaymentState.Initiated;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        _history.Add(new(Guid.NewGuid(), Id, null, PaymentState.Initiated, createdAt, "payment_initiated"));
    }

    public Guid Id { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid BillerId { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid? QuoteId { get; private set; }
    public Guid? AgentId { get; private set; }
    public decimal PrincipalAmount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public PaymentState Status { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? WalletHoldReference { get; private set; }
    public string? BillerTransactionReference { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? UnknownSince { get; private set; }
    public int StatusRequeryAttemptCount { get; private set; }
    public DateTimeOffset? NextStatusRequeryAt { get; private set; }
    public IReadOnlyList<PaymentStateChange> History => _history.AsReadOnly();

    /// <summary>Moves the payment to a permitted next state and appends history once.</summary>
    public void TransitionTo(PaymentState next, DateTimeOffset at, string? reason = null,
        string? billerTransactionReference = null, string? walletHoldReference = null)
    {
        if (Status == next)
        {
            return;
        }

        PaymentStateMachine.EnsureTransition(Status, next);
        var previous = Status;
        Status = next;
        UpdatedAt = at;
        if (next == PaymentState.Unknown)
        {
            UnknownSince = at;
            StatusRequeryAttemptCount = 0;
            NextStatusRequeryAt = at.AddMinutes(1);
        }

        if (next is PaymentState.Completed or PaymentState.Failed or PaymentState.Rejected)
        {
            FailureReason = next is PaymentState.Failed or PaymentState.Rejected ? reason : null;
        }

        if (billerTransactionReference is not null)
        {
            BillerTransactionReference = billerTransactionReference;
        }

        if (walletHoldReference is not null)
        {
            WalletHoldReference = walletHoldReference;
        }

        _history.Add(new(Guid.NewGuid(), Id, previous, next, at, reason));
    }

    /// <summary>Records a status-only retry and schedules the next bounded check.</summary>
    public bool RecordStatusRequery(DateTimeOffset at, IReadOnlyList<TimeSpan> retryDelays)
    {
        if (Status != PaymentState.Unknown || StatusRequeryAttemptCount >= retryDelays.Count)
        {
            return false;
        }

        StatusRequeryAttemptCount++;
        NextStatusRequeryAt = StatusRequeryAttemptCount < retryDelays.Count
            ? at.Add(retryDelays[StatusRequeryAttemptCount])
            : null;
        UpdatedAt = at;
        return true;
    }

    private static void ValidateMoney(decimal value, string name, bool allowZero)
    {
        if (value < 0m || (!allowZero && value == 0m) || decimal.Round(value, 2) != value)
        {
            throw new ArgumentOutOfRangeException(name, "Payment amounts must use non-negative EGP with at most two decimal places.");
        }
    }
}

/// <summary>An immutable payment lifecycle history item.</summary>
public sealed record PaymentStateChange(Guid Id, Guid PaymentId, PaymentState? From, PaymentState To, DateTimeOffset ChangedAt, string? Reason);
