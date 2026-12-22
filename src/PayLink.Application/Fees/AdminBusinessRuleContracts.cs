using PayLink.Application.Common;
using PayLink.Domain.Fees;

namespace PayLink.Application.Fees;

public sealed record FeeRuleUpdate(string ServiceCode, FeeRuleType Type, decimal FixedAmount,
    decimal PercentageRate, decimal MinimumFee, IReadOnlyList<FeeTier> Tiers, string Reason);
public sealed record DailyLimitUpdate(string VerificationLevel, decimal Amount, string Reason);

public interface IAdminBusinessRuleService
{
    Task<OperationResult<bool>> UpdateFeeRuleAsync(Guid administratorId, FeeRuleUpdate request, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> UpdateDailyLimitAsync(Guid administratorId, DailyLimitUpdate request, CancellationToken cancellationToken = default);
}
