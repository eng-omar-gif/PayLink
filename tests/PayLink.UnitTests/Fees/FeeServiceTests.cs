using PayLink.Application.Fees;
using PayLink.Domain.Fees;
using PayLink.Domain.Payments;

namespace PayLink.UnitTests.Fees;

public sealed class FeeServiceTests
{
    [Fact]
    public void Calculates_service_fee_and_total()
    {
        var serviceId = Guid.NewGuid();
        var rule = new FeeRule(Guid.NewGuid(), serviceId, FeeRuleType.Fixed, fixedAmount: 2.50m);
        var service = new FeeService(new RuleProvider(rule), new CommissionRule());

        var result = service.CalculateFee(new("ELECTRICITY", Guid.NewGuid(), 350m, DateTimeOffset.UtcNow));

        Assert.Equal(2.50m, result.FeeAmount);
        Assert.Equal(352.50m, result.TotalAmount);
    }

    [Fact]
    public void Applies_promotion_only_for_selected_biller_inside_half_open_window()
    {
        var now = DateTimeOffset.Parse("2026-11-25T00:00:00+02:00");
        var biller = Guid.NewGuid();
        var rule = new FeeRule(Guid.NewGuid(), Guid.NewGuid(), FeeRuleType.Fixed, fixedAmount: 2.50m);
        var promotion = new FeePromotion(Guid.NewGuid(), biller, now, now.AddDays(1));
        var service = new FeeService(new RuleProvider(rule, promotion), new CommissionRule());

        var promoted = service.CalculateFee(new("ELECTRICITY", biller, 350m, now));
        var otherBiller = service.CalculateFee(new("ELECTRICITY", Guid.NewGuid(), 350m, now));
        var atEnd = service.CalculateFee(new("ELECTRICITY", biller, 350m, now.AddDays(1)));

        Assert.Equal(0m, promoted.FeeAmount);
        Assert.Equal(2.50m, otherBiller.FeeAmount);
        Assert.Equal(2.50m, atEnd.FeeAmount);
        Assert.Equal(0m, service.CalculateAgentCommission(promoted.FeeAmount, PaymentState.Completed));
        Assert.Equal(1m, service.CalculateAgentCommission(otherBiller.FeeAmount, PaymentState.Completed));
    }

    [Fact]
    public void Commission_is_not_earned_before_payment_completion()
    {
        var service = new FeeService(new RuleProvider(), new CommissionRule());
        Assert.Equal(0m, service.CalculateAgentCommission(2.5m, PaymentState.Unknown));
        Assert.Equal(0m, service.CalculateAgentCommission(2.5m, PaymentState.Failed));
        Assert.Equal(1m, service.CalculateAgentCommission(2.5m, PaymentState.Completed));
    }

    private sealed class RuleProvider(FeeRule? rule = null, FeePromotion? promotion = null) : IFeeRuleProvider
    {
        public FeeRule? GetRule(string serviceCode, DateTimeOffset at) => rule;
        public FeePromotion? GetPromotion(Guid billerId, DateTimeOffset at) => promotion?.Applies(billerId, at) == true ? promotion : null;
    }
}
