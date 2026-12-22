using Microsoft.Extensions.Configuration;
using System.Text.Json;
using PayLink.Application.Fees;
using PayLink.Domain.Fees;

namespace PayLink.Infrastructure.Configuration;

/// <summary>Reads validated fee configuration. JSON configuration reloads are observed without restarting the API.</summary>
public sealed class ConfigurationFeeRuleProvider(IConfiguration configuration, RuntimeBusinessRuleStore store) : IFeeRuleProvider
{
    public FeeRule? GetRule(string serviceCode, DateTimeOffset at)
    {
        var normalizedCode = Normalize(serviceCode);
        var overrideText = store.Get($"Fees:{normalizedCode}");
        if (overrideText is not null)
        {
            var configured = JsonSerializer.Deserialize<FeeRuleOverrideValue>(overrideText)
                ?? throw new InvalidOperationException($"The persisted fee rule for '{serviceCode}' is invalid.");
            if (!Enum.TryParse<FeeRuleType>(configured.Type, true, out var overrideType))
            {
                throw new InvalidOperationException($"The persisted fee rule type for '{serviceCode}' is invalid.");
            }
            return new FeeRule(GuidFrom($"fee:{normalizedCode}"), GuidFrom($"service:{normalizedCode}"), overrideType,
                configured.FixedAmount, configured.PercentageRate, configured.MinimumFee,
                overrideType == FeeRuleType.Tiered ? configured.Tiers : null);
        }

        var section = configuration.GetSection($"BusinessRules:Fees:{normalizedCode}");
        if (!section.Exists())
        {
            return null;
        }

        var typeText = section["Type"];
        if (!Enum.TryParse<FeeRuleType>(typeText, ignoreCase: true, out var type))
        {
            throw new InvalidOperationException($"BusinessRules:Fees:{serviceCode}:Type is invalid.");
        }

        var rule = new FeeRule(
            ReadGuid(section["RuleId"]) ?? GuidFrom($"fee:{serviceCode}"),
            ReadGuid(section["ServiceId"]) ?? GuidFrom($"service:{serviceCode}"),
            type,
            section.GetValue("FixedAmount", 0m),
            section.GetValue("PercentageRate", 0m),
            section.GetValue("MinimumFee", 0m),
            type == FeeRuleType.Tiered ? ReadTiers(section.GetSection("Tiers")) : null);
        return rule;
    }

    public FeePromotion? GetPromotion(Guid billerId, DateTimeOffset at)
    {
        var section = configuration.GetSection("BusinessRules:Promotion");
        if (!section.GetValue("Enabled", false))
        {
            return null;
        }

        var selectedBiller = ReadGuid(section["BillerId"]);
        if (selectedBiller is null || selectedBiller.Value != billerId)
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(section["StartsAt"], out var starts) || !DateTimeOffset.TryParse(section["EndsAt"], out var ends))
        {
            throw new InvalidOperationException("BusinessRules:Promotion requires valid StartsAt and EndsAt values.");
        }

        if (ends <= starts)
        {
            throw new InvalidOperationException("BusinessRules:Promotion:EndsAt must be after StartsAt.");
        }

        return new FeePromotion(ReadGuid(section["PromotionId"]) ?? GuidFrom("promotion:configured"), billerId, starts, ends);
    }

    private static IReadOnlyList<FeeTier> ReadTiers(IConfigurationSection section)
        => section.GetChildren().Select(t => new FeeTier(t.GetValue<decimal?>("UpToPrincipalInclusive"), t.GetValue<decimal>("FeeAmount"))).ToArray();

    private static string Normalize(string serviceCode) => serviceCode.Trim().Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
    private static Guid? ReadGuid(string? value) => Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    private static Guid GuidFrom(string value) => new(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(value)));
}

public sealed record FeeRuleOverrideValue(string Type, decimal FixedAmount, decimal PercentageRate,
    decimal MinimumFee, FeeTier[] Tiers);
