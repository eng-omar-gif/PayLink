namespace PayLink.Domain.Fees;

/// <summary>Fee configuration for a service. Fee behaviour and editable values stay separate.</summary>
public sealed class FeeRule
{
    private readonly List<FeeTier> _tiers = [];
    private FeeRule() { }

    public FeeRule(Guid id, Guid serviceId, FeeRuleType type, decimal fixedAmount = 0m,
        decimal percentageRate = 0m, decimal minimumFee = 0m, IEnumerable<FeeTier>? tiers = null,
        DateTimeOffset? effectiveFrom = null, DateTimeOffset? effectiveTo = null)
    {
        if (id == Guid.Empty || serviceId == Guid.Empty)
        {
            throw new ArgumentException("Fee rule and service identifiers are required.");
        }

        ValidateMoney(fixedAmount, nameof(fixedAmount));
        ValidateMoney(minimumFee, nameof(minimumFee));
        if (percentageRate is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageRate));
        }

        if (effectiveTo.HasValue && effectiveFrom.HasValue && effectiveTo <= effectiveFrom)
        {
            throw new ArgumentException("Fee rule end must be after its start.");
        }

        Id = id;
        ServiceId = serviceId;
        Type = type;
        FixedAmount = fixedAmount;
        PercentageRate = percentageRate;
        MinimumFee = minimumFee;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        foreach (var tier in tiers ?? [])
        {
            _tiers.Add(tier);
        }

        if (type == FeeRuleType.Tiered && _tiers.Count == 0)
        {
            throw new ArgumentException("Tiered fee rules require at least one tier.", nameof(tiers));
        }
    }

    public Guid Id { get; private set; }
    public Guid ServiceId { get; private set; }
    public FeeRuleType Type { get; private set; }
    public decimal FixedAmount { get; private set; }
    public decimal PercentageRate { get; private set; }
    public decimal MinimumFee { get; private set; }
    public IReadOnlyList<FeeTier> Tiers => _tiers.AsReadOnly();
    public DateTimeOffset? EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }

    public bool IsEffectiveAt(DateTimeOffset at) => (!EffectiveFrom.HasValue || at >= EffectiveFrom) && (!EffectiveTo.HasValue || at < EffectiveTo);

    public decimal Calculate(decimal principal)
    {
        ValidateMoney(principal, nameof(principal));
        var fee = FeeCalculationStrategies.For(Type).Calculate(this, principal);
        return decimal.Round(fee, 2, MidpointRounding.AwayFromZero);
    }

    private static void ValidateMoney(decimal value, string name)
    {
        if (value < 0m || decimal.Round(value, 2) != value)
        {
            throw new ArgumentOutOfRangeException(name, "Fee values require non-negative EGP precision to two decimals.");
        }
    }
}

public enum FeeRuleType { Fixed, Percentage, Tiered, Promotional }

/// <summary>One tier; a null upper limit means no upper bound.</summary>
public sealed record FeeTier
{
    public FeeTier(decimal? upToPrincipalInclusive, decimal feeAmount)
    {
        if (upToPrincipalInclusive is < 0m || (upToPrincipalInclusive.HasValue && decimal.Round(upToPrincipalInclusive.Value, 2) != upToPrincipalInclusive.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(upToPrincipalInclusive));
        }

        if (feeAmount < 0m || decimal.Round(feeAmount, 2) != feeAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(feeAmount));
        }

        UpToPrincipalInclusive = upToPrincipalInclusive;
        FeeAmount = feeAmount;
    }

    public decimal? UpToPrincipalInclusive { get; }
    public decimal FeeAmount { get; }
}

/// <summary>Configured zero-fee promotion for one biller during an Africa/Cairo-local interval.</summary>
public sealed record FeePromotion(Guid Id, Guid BillerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt)
{
    public bool Applies(Guid billerId, DateTimeOffset at) => BillerId == billerId && StartsAt <= at && at < EndsAt;
}
