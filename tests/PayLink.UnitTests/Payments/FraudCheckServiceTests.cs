using PayLink.Application.Payments;
using PayLink.Domain.Accounts;

namespace PayLink.UnitTests.Payments;

public sealed class FraudCheckServiceTests
{
    private readonly FraudCheckService _service = new(new FraudRuleSettings());

    [Fact]
    public void Rejects_inactive_account_and_out_of_range_principal()
    {
        Assert.Equal("account_inactive", _service.Assess(Request(active: false), VerificationLevel.Basic).RejectionCode);
        Assert.Equal("below_minimum", _service.Assess(Request(amount: 4.99m), VerificationLevel.Basic).RejectionCode);
        Assert.Equal("above_single_limit", _service.Assess(Request(amount: 10000.01m), VerificationLevel.Verified).RejectionCode);
    }

    [Fact]
    public void Applies_basic_and_verified_daily_limits_to_principal()
    {
        Assert.True(_service.Assess(Request(amount: 100m, exposure: 4900m), VerificationLevel.Basic).Allowed);
        Assert.Equal("daily_limit_exceeded", _service.Assess(Request(amount: 100.01m, exposure: 4900m), VerificationLevel.Basic).RejectionCode);
        Assert.True(_service.Assess(Request(amount: 10000m, exposure: 20000m), VerificationLevel.Verified).Allowed);
    }

    [Fact]
    public void Sixth_attempt_creates_ten_minute_block_and_active_block_is_not_extended()
    {
        var now = DateTimeOffset.UtcNow;
        var sixth = _service.Assess(Request(attempts: 5, now: now), VerificationLevel.Basic);
        Assert.True(sixth.ShouldCreateVelocityBlock);
        Assert.Equal(now.AddMinutes(10), sixth.VelocityBlockedUntil);

        var active = _service.Assess(Request(attempts: 9, blockedUntil: now.AddMinutes(3), now: now), VerificationLevel.Basic);
        Assert.False(active.Allowed);
        Assert.False(active.ShouldCreateVelocityBlock);
        Assert.Equal("velocity_block", active.RejectionCode);
    }

    private static FraudAssessmentRequest Request(bool active = true, decimal amount = 5m, decimal exposure = 0m,
        int attempts = 0, DateTimeOffset? blockedUntil = null, DateTimeOffset? now = null)
        => new(Guid.NewGuid(), active, amount, exposure, attempts, blockedUntil, now ?? DateTimeOffset.UtcNow);
}
