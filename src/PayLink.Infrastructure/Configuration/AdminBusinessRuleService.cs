using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Common;
using PayLink.Application.Fees;
using PayLink.Domain.Fees;
using PayLink.Infrastructure.Persistence;

namespace PayLink.Infrastructure.Configuration;

/// <summary>Persists validated fee and limit edits and updates the live rule provider after commit.</summary>
public sealed class AdminBusinessRuleService(PayLinkDbContext db, RuntimeBusinessRuleStore store, TimeProvider timeProvider)
    : IAdminBusinessRuleService
{
    public async Task<OperationResult<bool>> UpdateFeeRuleAsync(Guid administratorId, FeeRuleUpdate request, CancellationToken cancellationToken = default)
    {
        if (administratorId == Guid.Empty || request is null || !Enum.IsDefined(request.Type) || string.IsNullOrWhiteSpace(request.ServiceCode)
            || request.ServiceCode.Trim().Length > 40 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 300)
        {
            return OperationResult<bool>.Failure("invalid_fee_rule", "Service code, administrator, and a reason of at most 300 characters are required.");
        }

        var code = Normalize(request.ServiceCode);
        if (!await db.BillerServices.AsNoTracking().AnyAsync(x => x.Code == code, cancellationToken))
        {
            return OperationResult<bool>.Failure("service_not_found", "The service code is not present in the biller catalog.");
        }
        var tiers = request.Tiers?.ToArray() ?? [];
        try
        {
            _ = new FeeRule(Guid.NewGuid(), Guid.NewGuid(), request.Type, request.FixedAmount,
                request.PercentageRate, request.MinimumFee, request.Type == FeeRuleType.Tiered ? tiers : null);
        }
        catch (ArgumentException exception)
        {
            return OperationResult<bool>.Failure("invalid_fee_rule", exception.Message);
        }

        if (request.Type == FeeRuleType.Tiered && tiers.Zip(tiers.Skip(1), (left, right) => left.UpToPrincipalInclusive is null || right.UpToPrincipalInclusive is not null && right.UpToPrincipalInclusive <= left.UpToPrincipalInclusive).Any(x => x))
        {
            return OperationResult<bool>.Failure("invalid_fee_rule", "Tier limits must be strictly increasing and only the final tier may be unlimited.");
        }

        var key = $"Fees:{code}";
        var value = JsonSerializer.Serialize(new FeeRuleOverrideValue(request.Type.ToString(), request.FixedAmount,
            request.PercentageRate, request.MinimumFee, tiers));
        await UpsertAsync(key, value, administratorId, request.Reason.Trim(), cancellationToken);
        store.Set(key, value);
        return OperationResult<bool>.Success(true);
    }

    public async Task<OperationResult<bool>> UpdateDailyLimitAsync(Guid administratorId, DailyLimitUpdate request, CancellationToken cancellationToken = default)
    {
        if (administratorId == Guid.Empty || request is null || request.Amount <= 0m
            || decimal.Round(request.Amount, 2) != request.Amount || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length > 300 || request.VerificationLevel is not ("Basic" or "Verified"))
        {
            return OperationResult<bool>.Failure("invalid_daily_limit", "Choose Basic or Verified, a positive two-decimal amount, and a reason of at most 300 characters.");
        }

        var key = $"DailyPaymentLimits:{request.VerificationLevel}";
        var value = request.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await UpsertAsync(key, value, administratorId, request.Reason.Trim(), cancellationToken);
        store.Set(key, value);
        return OperationResult<bool>.Success(true);
    }

    private async Task UpsertAsync(string key, string value, Guid actorId, string reason, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var setting = await db.AdminBusinessRuleOverrides.SingleOrDefaultAsync(x => x.Key == key, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var before = setting?.Value;
        if (setting is null)
        {
            db.AdminBusinessRuleOverrides.Add(new AdminBusinessRuleOverride(key, value, actorId, reason, now));
        }
        else
        {
            setting.Update(value, actorId, reason, now);
        }
        db.AdminAuditRecords.Add(new AdminAuditRecord(Guid.NewGuid(), actorId, "BusinessRuleUpdated", key, reason,
            JsonSerializer.Serialize(new { Before = before, After = value }), now));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static string Normalize(string value) => value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
}
