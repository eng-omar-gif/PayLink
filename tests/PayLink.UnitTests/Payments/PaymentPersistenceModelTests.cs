using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PayLink.Domain.Payments;
using PayLink.Infrastructure.Persistence;

namespace PayLink.UnitTests.Payments;

public sealed class PaymentPersistenceModelTests
{
    [Fact]
    public void Payment_state_change_id_is_client_generated_not_store_generated()
    {
        using var db = new PayLinkDbContext(new DbContextOptionsBuilder<PayLinkDbContext>().Options);
        var id = db.Model.FindEntityType(typeof(PaymentStateChange))!
            .FindProperty(nameof(PaymentStateChange.Id))!;

        Assert.Equal(ValueGenerated.Never, id.ValueGenerated);

        var now = DateTimeOffset.UtcNow;
        var payment = new Payment(Guid.NewGuid(), "PL-state-test", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            10m, 0m, "EGP", now);
        db.Payments.Add(payment);
        db.ChangeTracker.AcceptAllChanges();
        payment.TransitionTo(PaymentState.FundsHeld, now.AddSeconds(1));
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(payment.History[^1]).State);
    }
}
