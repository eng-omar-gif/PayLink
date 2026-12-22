using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Notifications;
using PayLink.Domain.Reconciliation;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Table mapping for notifications and reconciliation. PayLinkDbContext calls <see cref="Configure"/> once.</summary>
internal static class NotificationReconciliationModel
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationMessage>(e =>
        {
            e.ToTable("NotificationMessages");
            e.HasKey(x => x.Id);
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.EventKind).HasMaxLength(20).IsRequired();
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Recipient).HasMaxLength(200).IsRequired();
            e.Property(x => x.Content).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.IsRead).HasDefaultValue(false).IsRequired();
            e.Property(x => x.LastError).HasMaxLength(300);
            e.HasIndex(x => new { x.PaymentReference, x.EventKind, x.Channel }).IsUnique();
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            e.HasOne<PayLink.Domain.Accounts.Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ReconciliationDifference>(e =>
        {
            e.ToTable("ReconciliationDifferences");
            e.HasKey(x => x.Id);
            e.Property(x => x.BillerCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PayLinkStatus).HasMaxLength(20);
            e.Property(x => x.SettlementStatus).HasMaxLength(30);
            e.Property(x => x.PayLinkAmount).HasPrecision(18, 2);
            e.Property(x => x.SettlementAmount).HasPrecision(18, 2);
            e.Property(x => x.Detail).HasMaxLength(500).IsRequired();
            e.Property(x => x.ReviewStatus).HasConversion<string>().HasMaxLength(15);
            e.HasIndex(x => new { x.BillerId, x.BusinessDate, x.Kind, x.PaymentReference }).IsUnique();
            e.HasIndex(x => new { x.ReviewStatus, x.BusinessDate });
            e.HasOne<PayLink.Domain.Catalog.Biller>().WithMany().HasForeignKey(x => x.BillerId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
