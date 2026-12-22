namespace PayLink.Domain.Payments;

/// <summary>Immutable bill inquiry and fee snapshot that a customer can accept once.</summary>
public sealed class PaymentQuote
{
    private PaymentQuote() { }

    public PaymentQuote(Guid id, Guid customerId, Guid billerId, Guid serviceId, string billerCode, string serviceCode, string adapterKey,
        decimal principalAmount, decimal baseFeeAmount, decimal promotionDiscountAmount, decimal feeAmount,
        decimal totalAmount, Guid? feeRuleId, Guid? promotionId, string customerInputsJson,
        string? billerInquiryReference, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty || billerId == Guid.Empty || serviceId == Guid.Empty)
        {
            throw new ArgumentException("Quote and related identifiers are required.");
        }

        if (expiresAt <= createdAt)
        {
            throw new ArgumentException("Quote expiry must be after its creation.", nameof(expiresAt));
        }

        ValidateAmount(principalAmount, nameof(principalAmount));
        ValidateAmount(baseFeeAmount, nameof(baseFeeAmount), true);
        ValidateAmount(promotionDiscountAmount, nameof(promotionDiscountAmount), true);
        ValidateAmount(feeAmount, nameof(feeAmount), true);
        ValidateAmount(totalAmount, nameof(totalAmount));
        if (checked(principalAmount + feeAmount) != totalAmount || feeAmount != baseFeeAmount - promotionDiscountAmount)
        {
            throw new ArgumentException("Quote totals and promotion discount do not match their amounts.");
        }

        Id = id;
        CustomerId = customerId;
        BillerId = billerId;
        ServiceId = serviceId;
        BillerCode = Required(billerCode, nameof(billerCode), 30);
        ServiceCode = Required(serviceCode, nameof(serviceCode), 40);
        AdapterKey = Required(adapterKey, nameof(adapterKey), 60);
        PrincipalAmount = principalAmount;
        BaseFeeAmount = baseFeeAmount;
        PromotionDiscountAmount = promotionDiscountAmount;
        FeeAmount = feeAmount;
        TotalAmount = totalAmount;
        FeeRuleId = feeRuleId;
        PromotionId = promotionId;
        CustomerInputsJson = Required(customerInputsJson, nameof(customerInputsJson), 4000);
        BillerInquiryReference = billerInquiryReference;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Status = PaymentQuoteStatus.Offered;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid BillerId { get; private set; }
    public Guid ServiceId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public string ServiceCode { get; private set; } = string.Empty;
    public string AdapterKey { get; private set; } = string.Empty;
    public decimal PrincipalAmount { get; private set; }
    public decimal BaseFeeAmount { get; private set; }
    public decimal PromotionDiscountAmount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public Guid? FeeRuleId { get; private set; }
    public Guid? PromotionId { get; private set; }
    public string CustomerInputsJson { get; private set; } = "{}";
    public string? BillerInquiryReference { get; private set; }
    public PaymentQuoteStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? AcceptedAt { get; private set; }

    public bool Accept(Guid customerId, DateTimeOffset at)
    {
        if (customerId != CustomerId || at >= ExpiresAt || Status != PaymentQuoteStatus.Offered)
        {
            return false;
        }

        Status = PaymentQuoteStatus.Accepted;
        AcceptedAt = at;
        return true;
    }

    private static void ValidateAmount(decimal amount, string name, bool allowZero = false)
    {
        if (amount < 0m || (!allowZero && amount == 0m) || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(name, "Quote amounts must use non-negative EGP precision to two decimals.");
        }
    }
    private static string Required(string value, string name, int max)
        => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim() : throw new ArgumentException($"{name} is required and must not exceed {max} characters.", name);
}

public enum PaymentQuoteStatus { Offered, Accepted, Superseded }
