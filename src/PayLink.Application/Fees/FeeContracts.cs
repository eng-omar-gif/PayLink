using PayLink.Domain.Fees;
using PayLink.Domain.Payments;

namespace PayLink.Application.Fees;

/// <summary>Business inputs for a fee quote.</summary>
public sealed record FeeCalculationRequest(string ServiceCode, Guid BillerId, decimal PrincipalAmount, DateTimeOffset EvaluatedAt);
/// <summary>Breakdown that can be snapshotted on an accepted quote and payment.</summary>
public sealed record FeeCalculationResult(decimal BaseFee, decimal PromotionDiscount, decimal FeeAmount, decimal TotalAmount, Guid? FeeRuleId, Guid? PromotionId);

/// <summary>Provides the currently effective fee rules and promotions.</summary>
public interface IFeeRuleProvider
{
    FeeRule? GetRule(string serviceCode, DateTimeOffset at);
    FeePromotion? GetPromotion(Guid billerId, DateTimeOffset at);
}

/// <summary>Calculates customer fees and agent commissions using approved rules.</summary>
public interface IFeeService
{
    FeeCalculationResult CalculateFee(FeeCalculationRequest request);
    decimal CalculateAgentCommission(decimal chargedFee, PaymentState paymentStatus);
}

/// <summary>Applies an effective configured rule; promotions reduce the fee to zero for one biller.</summary>
public sealed class FeeService(IFeeRuleProvider rules, CommissionRule commissionRule) : IFeeService
{
    public FeeCalculationResult CalculateFee(FeeCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ServiceCode) || request.BillerId == Guid.Empty)
        {
            throw new ArgumentException("Service and biller are required.", nameof(request));
        }

        var rule = rules.GetRule(request.ServiceCode, request.EvaluatedAt)
            ?? throw new InvalidOperationException($"No active fee rule exists for service '{request.ServiceCode}'.");
        if (!rule.IsEffectiveAt(request.EvaluatedAt))
        {
            throw new InvalidOperationException("No active fee rule exists for this payment time.");
        }

        var baseFee = rule.Calculate(request.PrincipalAmount);
        var promotion = rules.GetPromotion(request.BillerId, request.EvaluatedAt);
        var discount = promotion?.Applies(request.BillerId, request.EvaluatedAt) == true ? baseFee : 0m;
        var fee = baseFee - discount;
        return new(baseFee, discount, fee, checked(request.PrincipalAmount + fee), rule.Id, discount > 0m ? promotion!.Id : null);
    }

    public decimal CalculateAgentCommission(decimal chargedFee, PaymentState paymentStatus)
        => commissionRule.Calculate(chargedFee, paymentStatus);
}
