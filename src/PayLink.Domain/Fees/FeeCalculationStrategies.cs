namespace PayLink.Domain.Fees;

/// <summary>Calculates a configured fee without embedding service-specific decisions in the payment workflow.</summary>
public interface IFeeCalculationStrategy
{
    FeeRuleType RuleType { get; }
    decimal Calculate(FeeRule rule, decimal principalAmount);
}

/// <summary>Resolves a calculation strategy for a fee rule.</summary>
public static class FeeCalculationStrategies
{
    private static readonly IReadOnlyDictionary<FeeRuleType, IFeeCalculationStrategy> Strategies =
        new IFeeCalculationStrategy[]
        {
            new FixedFeeCalculationStrategy(),
            new PercentageFeeCalculationStrategy(),
            new TieredFeeCalculationStrategy(),
            new PromotionalFeeCalculationStrategy()
        }.ToDictionary(x => x.RuleType);

    public static IFeeCalculationStrategy For(FeeRuleType type)
        => Strategies.TryGetValue(type, out var strategy) ? strategy : throw new ArgumentOutOfRangeException(nameof(type));

    private sealed class FixedFeeCalculationStrategy : IFeeCalculationStrategy
    {
        public FeeRuleType RuleType => FeeRuleType.Fixed;
        public decimal Calculate(FeeRule rule, decimal principalAmount) => rule.FixedAmount;
    }

    private sealed class PromotionalFeeCalculationStrategy : IFeeCalculationStrategy
    {
        public FeeRuleType RuleType => FeeRuleType.Promotional;
        public decimal Calculate(FeeRule rule, decimal principalAmount) => rule.FixedAmount;
    }

    private sealed class PercentageFeeCalculationStrategy : IFeeCalculationStrategy
    {
        public FeeRuleType RuleType => FeeRuleType.Percentage;
        public decimal Calculate(FeeRule rule, decimal principalAmount)
            => Math.Max(rule.MinimumFee, decimal.Round(principalAmount * rule.PercentageRate, 2, MidpointRounding.AwayFromZero));
    }

    private sealed class TieredFeeCalculationStrategy : IFeeCalculationStrategy
    {
        public FeeRuleType RuleType => FeeRuleType.Tiered;
        public decimal Calculate(FeeRule rule, decimal principalAmount)
            => rule.Tiers.OrderBy(t => t.UpToPrincipalInclusive ?? decimal.MaxValue)
                .FirstOrDefault(t => !t.UpToPrincipalInclusive.HasValue || principalAmount <= t.UpToPrincipalInclusive.Value)?.FeeAmount
                ?? throw new InvalidOperationException("No fee tier applies to the payment amount.");
    }
}
