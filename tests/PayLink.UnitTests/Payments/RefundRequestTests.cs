using PayLink.Domain.Payments;

namespace PayLink.UnitTests.Payments;

public sealed class RefundRequestTests
{
    [Fact]
    public void Approval_requires_bill_reversal_reference_and_is_final()
    {
        var now = DateTimeOffset.Parse("2026-12-18T10:00:00Z");
        var refund = Create(now);
        Assert.Throws<ArgumentException>(() => refund.Approve(Guid.NewGuid(), " ", now.AddMinutes(1)));

        refund.Approve(Guid.NewGuid(), "BILLER-REV-123", now.AddMinutes(1));

        Assert.Equal(PaymentRefundStatus.Approved, refund.Status);
        Assert.Equal("BILLER-REV-123", refund.BillerReversalReference);
        Assert.Throws<InvalidOperationException>(() => refund.Reject(Guid.NewGuid(), "late refusal", now.AddMinutes(2)));
    }

    [Fact]
    public void Rejection_requires_reason_and_does_not_change_payment_state()
    {
        var now = DateTimeOffset.Parse("2026-12-18T10:00:00Z");
        var refund = Create(now);
        Assert.Throws<ArgumentException>(() => refund.Reject(Guid.NewGuid(), " ", now.AddMinutes(1)));

        refund.Reject(Guid.NewGuid(), "Biller did not reverse the payment", now.AddMinutes(1));

        Assert.Equal(PaymentRefundStatus.Rejected, refund.Status);
        Assert.Equal("Biller did not reverse the payment", refund.DecisionReason);
    }

    private static PaymentRefundRequest Create(DateTimeOffset now)
        => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "PL-refund-test", 352.50m, now);
}
