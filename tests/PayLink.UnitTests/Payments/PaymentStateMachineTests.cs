using PayLink.Domain.Payments;

namespace PayLink.UnitTests.Payments;

public sealed class PaymentStateMachineTests
{
    [Fact]
    public void Unknown_payment_schedules_three_status_checks_then_stops()
    {
        var payment = new Payment(Guid.NewGuid(), "P-2", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, 2.5m, "EGP", DateTimeOffset.UtcNow);
        var start = DateTimeOffset.Parse("2026-12-18T10:00:00Z");
        payment.TransitionTo(PaymentState.FundsHeld, start);
        payment.TransitionTo(PaymentState.SentToBiller, start);
        payment.TransitionTo(PaymentState.Unknown, start);
        var delays = new[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15) };

        Assert.Equal(start.AddMinutes(1), payment.NextStatusRequeryAt);
        Assert.True(payment.RecordStatusRequery(start.AddMinutes(1), delays));
        Assert.Equal(start.AddMinutes(6), payment.NextStatusRequeryAt);
        Assert.True(payment.RecordStatusRequery(start.AddMinutes(6), delays));
        Assert.Equal(start.AddMinutes(21), payment.NextStatusRequeryAt);
        Assert.True(payment.RecordStatusRequery(start.AddMinutes(21), delays));
        Assert.Null(payment.NextStatusRequeryAt);
        Assert.False(payment.RecordStatusRequery(start.AddMinutes(40), delays));
    }

    [Theory]
    [InlineData(PaymentState.Initiated, PaymentState.FundsHeld)]
    [InlineData(PaymentState.Initiated, PaymentState.Rejected)]
    [InlineData(PaymentState.FundsHeld, PaymentState.SentToBiller)]
    [InlineData(PaymentState.SentToBiller, PaymentState.Completed)]
    [InlineData(PaymentState.SentToBiller, PaymentState.Failed)]
    [InlineData(PaymentState.SentToBiller, PaymentState.Unknown)]
    [InlineData(PaymentState.Unknown, PaymentState.Completed)]
    [InlineData(PaymentState.Unknown, PaymentState.Failed)]
    [InlineData(PaymentState.Failed, PaymentState.Refunded)]
    public void Allows_only_documented_transitions(PaymentState from, PaymentState to)
        => Assert.True(PaymentStateMachine.CanTransition(from, to));

    [Theory]
    [InlineData(PaymentState.Completed, PaymentState.Refunded)]
    [InlineData(PaymentState.Unknown, PaymentState.Refunded)]
    [InlineData(PaymentState.Rejected, PaymentState.FundsHeld)]
    [InlineData(PaymentState.Refunded, PaymentState.Completed)]
    public void Refuses_invalid_transitions(PaymentState from, PaymentState to)
        => Assert.False(PaymentStateMachine.CanTransition(from, to));

    [Fact]
    public void Duplicate_transition_does_not_duplicate_history()
    {
        var now = DateTimeOffset.UtcNow;
        var payment = new Payment(Guid.NewGuid(), "P-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, 2.5m, "EGP", now);
        payment.TransitionTo(PaymentState.FundsHeld, now.AddSeconds(1));
        payment.TransitionTo(PaymentState.FundsHeld, now.AddSeconds(2));
        Assert.Equal(2, payment.History.Count);
    }
}
