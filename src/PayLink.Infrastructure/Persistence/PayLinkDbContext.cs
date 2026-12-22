using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Accounts;
using PayLink.Domain.Catalog;
using PayLink.Domain.Notifications;
using PayLink.Domain.Payments;
using PayLink.Domain.Reconciliation;
using PayLink.Domain.Wallet;
using PayLink.Domain.Support;
using PayLink.Infrastructure.Integrations;

namespace PayLink.Infrastructure.Persistence;

public sealed class PayLinkDbContext(DbContextOptions<PayLinkDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<FundHold> FundHolds => Set<FundHold>();
    public DbSet<AgentFundingConsent> AgentFundingConsents => Set<AgentFundingConsent>();
    public DbSet<Biller> Billers => Set<Biller>();
    public DbSet<BillerService> BillerServices => Set<BillerService>();
    public DbSet<BillerServiceField> BillerServiceFields => Set<BillerServiceField>();
    public DbSet<BillerCallbackInboxRecord> BillerCallbackInbox => Set<BillerCallbackInboxRecord>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentQuote> PaymentQuotes => Set<PaymentQuote>();
    public DbSet<PaymentStateChange> PaymentStatusHistory => Set<PaymentStateChange>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<PaymentVelocityBlock> PaymentVelocityBlocks => Set<PaymentVelocityBlock>();
    public DbSet<NotificationMessage> NotificationMessages => Set<NotificationMessage>();
    public DbSet<ReconciliationDifference> ReconciliationDifferences => Set<ReconciliationDifference>();
    public DbSet<AdminAuditRecord> AdminAuditRecords => Set<AdminAuditRecord>();
    public DbSet<PayLink.Domain.Payments.PaymentRefundRequest> RefundRequests => Set<PayLink.Domain.Payments.PaymentRefundRequest>();
    public DbSet<AdminBusinessRuleOverride> AdminBusinessRuleOverrides => Set<AdminBusinessRuleOverride>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("Customers");
            e.HasKey(x => x.Id);
            e.Property(x => x.ContactIdentifier).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.ContactIdentifier).IsUnique();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.Property(x => x.EmailAddress).HasMaxLength(254);
            e.Property(x => x.PhoneNumber).HasMaxLength(32);
            e.Property(x => x.VerificationLevel).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.IsAgent).HasDefaultValue(false).IsRequired();
            e.HasOne(x => x.Wallet).WithOne().HasForeignKey<Wallet>(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupportTicket>(e =>
        {
            e.ToTable("SupportTickets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Category).HasMaxLength(40).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(120).IsRequired();
            e.Property(x => x.Message).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Wallet>(e =>
        {
            e.ToTable("Wallets");
            e.HasKey(x => x.Id);
            e.Property(x => x.PublicIdentifier).HasColumnType("char(16)").HasMaxLength(16).IsFixedLength().IsUnicode(false).IsRequired();
            e.HasIndex(x => x.PublicIdentifier).IsUnique();
            e.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasIndex(x => x.CustomerId).IsUnique();
        });
        modelBuilder.Entity<LedgerEntry>(e =>
        {
            e.ToTable("WalletLedgerEntries", t => t.HasCheckConstraint("CK_WalletLedgerEntries_NonZeroDelta", "[AvailableDelta] <> 0 OR [HeldDelta] <> 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.Property(x => x.AvailableDelta).HasPrecision(18, 2);
            e.Property(x => x.HeldDelta).HasPrecision(18, 2);
            e.Property(x => x.Description).HasMaxLength(300);
            e.HasIndex(x => new { x.Reference, x.Type }).IsUnique();
            e.HasIndex(x => new { x.WalletId, x.CreatedAt });
            e.HasOne<Wallet>().WithMany().HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FundHold>(e =>
        {
            e.ToTable("FundHolds", t => t.HasCheckConstraint("CK_FundHolds_Amount_Positive", "[Amount] > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.PaymentReference).IsUnique();
            e.HasIndex(x => new { x.WalletId, x.Status });
            e.HasOne<Wallet>().WithMany().HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AgentFundingConsent>(e =>
        {
            e.ToTable("AgentFundingConsents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.AgentId, x.CustomerId, x.Reference }).IsUnique();
            e.HasIndex(x => new { x.AgentId, x.CustomerId, x.RevokedAt });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Biller>(e =>
        {
            e.ToTable("Billers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.ProtocolType).HasMaxLength(15).IsRequired();
            e.Property(x => x.ResponseMode).HasMaxLength(15).IsRequired();
            e.Property(x => x.AdapterKey).HasMaxLength(60).IsRequired();
            e.Property(x => x.RequestTimeoutSeconds).HasConversion<byte>();
            e.HasMany(x => x.Services).WithOne().HasForeignKey(x => x.BillerId).OnDelete(DeleteBehavior.Restrict);
            e.Navigation(x => x.Services).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<BillerService>(e =>
        {
            e.ToTable("BillerServices", t =>
            {
                t.HasCheckConstraint("CK_BillerServices_MinimumAmount_NonNegative", "[MinimumAmount] >= 0");
                t.HasCheckConstraint("CK_BillerServices_MaximumAmount_GreaterThanMinimum", "[MaximumAmount] > [MinimumAmount]");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.BillerId, x.Code }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Category).HasMaxLength(15).IsRequired();
            e.Property(x => x.AmountMode).HasMaxLength(15).IsRequired();
            e.Property(x => x.MinimumAmount).HasPrecision(18, 2);
            e.Property(x => x.MaximumAmount).HasPrecision(18, 2);
            e.HasMany(x => x.RequiredFields).WithOne().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.Navigation(x => x.RequiredFields).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<BillerServiceField>(e =>
        {
            e.ToTable("BillerServiceFields");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ServiceId, x.Key }).IsUnique();
            e.Property(x => x.Key).HasMaxLength(40).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.DataType).HasMaxLength(15).IsRequired();
            e.Property(x => x.ValidationPattern).HasMaxLength(200);
            e.Property(x => x.SortOrder).HasConversion<byte>();
        });
        modelBuilder.Entity<BillerCallbackInboxRecord>(e =>
        {
            e.ToTable("BillerCallbackInbox");
            e.HasKey(x => x.Id);
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Outcome).HasMaxLength(10).IsRequired();
            e.Property(x => x.ReasonCode).HasMaxLength(50);
            e.Property(x => x.DeduplicationKey).HasColumnType("binary(32)").IsRequired();
            e.HasIndex(x => x.DeduplicationKey).IsUnique();
            e.Property(x => x.ProcessingDisposition).HasMaxLength(30).IsRequired();
        });
        modelBuilder.Entity<PaymentQuote>(e =>
        {
            e.ToTable("PaymentQuotes");
            e.HasKey(x => x.Id);
            e.Property(x => x.ServiceCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.BillerCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.AdapterKey).HasMaxLength(60).IsRequired();
            e.Property(x => x.CustomerInputsJson).HasMaxLength(4000).IsRequired();
            e.Property(x => x.BillerInquiryReference).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            e.Property(x => x.BaseFeeAmount).HasPrecision(18, 2);
            e.Property(x => x.PromotionDiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.FeeAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        });
        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("Payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Reference).IsUnique();
            e.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.IdempotencyKey).HasMaxLength(100);
            e.Property(x => x.WalletHoldReference).HasMaxLength(100);
            e.Property(x => x.BillerTransactionReference).HasMaxLength(100);
            e.Property(x => x.FailureReason).HasMaxLength(300);
            e.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            e.Property(x => x.FeeAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property<byte[]>("RowVersion").IsRowVersion();
            e.HasIndex(x => new { x.CustomerId, x.Status, x.CreatedAt });
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            e.HasIndex(x => new { x.BillerId, x.BillerTransactionReference });
            e.HasOne<PaymentQuote>().WithMany().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.History).WithOne().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            e.Navigation(x => x.History).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<PaymentStateChange>(e =>
        {
            e.ToTable("PaymentStatusHistory");
            e.HasKey(x => x.Id);
            // The domain creates history IDs itself; EF must INSERT entries appended to an already tracked payment.
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.From).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.To).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(300);
            e.HasIndex(x => new { x.PaymentId, x.ChangedAt });
        });
        modelBuilder.Entity<IdempotencyRecord>(e =>
        {
            e.ToTable("IdempotencyRecords");
            e.HasKey(x => x.Id);
            e.Property(x => x.OperationType).HasMaxLength(30).IsRequired();
            e.Property(x => x.Key).HasMaxLength(100).IsRequired();
            e.Property(x => x.RequestFingerprint).HasMaxLength(128).IsRequired();
            e.Property(x => x.OriginalResult).HasMaxLength(4000);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.CustomerId, x.OperationType, x.Key }).IsUnique();
            e.HasIndex(x => x.PaymentId).IsUnique();
        });
        modelBuilder.Entity<PaymentVelocityBlock>(e =>
        {
            e.ToTable("PaymentVelocityBlocks");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CustomerId, x.ExpiresAt });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AdminAuditRecord>(e =>
        {
            e.ToTable("AdminAuditRecords");
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(60).IsRequired();
            e.Property(x => x.SubjectReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            e.Property(x => x.ChangeDetails).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => new { x.SubjectReference, x.OccurredAt });
        });
        modelBuilder.Entity<PaymentRefundRequest>(e =>
        {
            e.ToTable("RefundRequests");
            e.HasKey(x => x.Id);
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(15).IsRequired();
            e.Property(x => x.DecisionReason).HasMaxLength(300);
            e.Property(x => x.BillerReversalReference).HasMaxLength(100);
            e.HasIndex(x => x.PaymentId).IsUnique();
            e.HasOne<Payment>().WithMany().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AdminBusinessRuleOverride>(e =>
        {
            e.ToTable("AdminBusinessRuleOverrides");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(120);
            e.Property(x => x.Value).HasMaxLength(4000).IsRequired();
            e.Property(x => x.UpdatedBy).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(300).IsRequired();
        });
        NotificationReconciliationModel.Configure(modelBuilder);
    }
}

public sealed class AdminBusinessRuleOverride
{
    private AdminBusinessRuleOverride() { }
    public AdminBusinessRuleOverride(string key, string value, Guid updatedBy, string reason, DateTimeOffset updatedAt)
    {
        Key = key;
        Value = value;
        UpdatedBy = updatedBy;
        Reason = reason;
        UpdatedAt = updatedAt;
    }
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public Guid UpdatedBy { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }
    public void Update(string value, Guid actorId, string reason, DateTimeOffset at)
    {
        Value = value;
        UpdatedBy = actorId;
        Reason = reason;
        UpdatedAt = at;
    }
}

public sealed class AgentFundingConsent
{
    private AgentFundingConsent() { }
    public AgentFundingConsent(Guid id, Guid agentId, Guid customerId, string reference, DateTimeOffset grantedAt)
    {
        if (id == Guid.Empty || agentId == Guid.Empty || customerId == Guid.Empty || string.IsNullOrWhiteSpace(reference))
            throw new ArgumentException("Consent identifiers and reference are required.");
        Id = id;
        AgentId = agentId;
        CustomerId = customerId;
        Reference = reference;
        GrantedAt = grantedAt;
    }
    public Guid Id { get; private set; }
    public Guid AgentId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public DateTimeOffset GrantedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
}
