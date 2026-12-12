using PayLink.Domain.Fees;
using PayLink.Domain.Payments;

namespace PayLink.UnitTests.Fees;

public sealed class FeeRuleTests
{
    [Theory]
    [InlineData(0.01, 1.00)]
    [InlineData(100.00, 1.50)]
    [InlineData(101.00, 1.52)]
    public void Calculates_percentage_fee_with_minimum_and_half_up_rounding(decimal amount, decimal expected)
    {
        var rule = new FeeRule(Guid.NewGuid(), Guid.NewGuid(), FeeRuleType.Percentage, percentageRate: 0.015m, minimumFee: 1m);
        Assert.Equal(expected, rule.Calculate(amount));
    }

    [Theory]
    [InlineData(200.00, 2.00)]
    [InlineData(200.01, 4.00)]
    public void Calculates_tiered_internet_fee(decimal amount, decimal expected)
    {
        var rule = new FeeRule(Guid.NewGuid(), Guid.NewGuid(), FeeRuleType.Tiered,
            tiers: [new FeeTier(200m, 2m), new FeeTier(null, 4m)]);
        Assert.Equal(expected, rule.Calculate(amount));
    }

    [Fact]
    public void Promotion_is_biller_scoped_and_end_is_exclusive()
    {
        var biller = Guid.NewGuid(); var starts = DateTimeOffset.Parse("2026-11-25T00:00:00+02:00");
        var promotion = new FeePromotion(Guid.NewGuid(), biller, starts, starts.AddDays(1));
        Assert.True(promotion.Applies(biller, starts));
        Assert.False(promotion.Applies(biller, starts.AddDays(1)));
        Assert.False(promotion.Applies(Guid.NewGuid(), starts));
    }

    [Theory]
    [InlineData(PaymentState.Completed, 1.00)]
    [InlineData(PaymentState.Unknown, 0.00)]
    [InlineData(PaymentState.Failed, 0.00)]
    public void Commission_is_paid_only_after_completion(PaymentState status, decimal expected)
        => Assert.Equal(expected, new CommissionRule().Calculate(2.50m, status));
}
