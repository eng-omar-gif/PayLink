using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Accounts;
using PayLink.Domain.Catalog;
using PayLink.Domain.Wallet;
using PayLink.Infrastructure.Integrations;

namespace PayLink.Infrastructure.Persistence;

public sealed class PayLinkDbContext(DbContextOptions<PayLinkDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<FundHold> FundHolds => Set<FundHold>();
    public DbSet<AgentFundingConsent> AgentFundingConsents => Set<AgentFundingConsent>();
    public DbSet<Biller> Billers => Set<Biller>();
    public DbSet<BillerService> BillerServices => Set<BillerService>();
    public DbSet<BillerServiceField> BillerServiceFields => Set<BillerServiceField>();
    public DbSet<BillerCallbackInboxRecord> BillerCallbackInbox => Set<BillerCallbackInboxRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("Customers"); e.HasKey(x => x.Id);
            e.Property(x => x.ContactIdentifier).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.ContactIdentifier).IsUnique();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.Property(x => x.VerificationLevel).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Wallet).WithOne().HasForeignKey<Wallet>(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Wallet>(e =>
        {
            e.ToTable("Wallets"); e.HasKey(x => x.Id);
            e.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasIndex(x => x.CustomerId).IsUnique();
        });
        modelBuilder.Entity<LedgerEntry>(e =>
        {
            e.ToTable("WalletLedgerEntries", t => t.HasCheckConstraint("CK_WalletLedgerEntries_NonZeroDelta", "[AvailableDelta] <> 0 OR [HeldDelta] <> 0"));
            e.HasKey(x => x.Id); e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.Property(x => x.AvailableDelta).HasPrecision(18, 2); e.Property(x => x.HeldDelta).HasPrecision(18, 2);
            e.Property(x => x.Description).HasMaxLength(300); e.HasIndex(x => new { x.Reference, x.Type }).IsUnique();
            e.HasIndex(x => new { x.WalletId, x.CreatedAt });
            e.HasOne<Wallet>().WithMany().HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FundHold>(e =>
        {
            e.ToTable("FundHolds", t => t.HasCheckConstraint("CK_FundHolds_Amount_Positive", "[Amount] > 0"));
            e.HasKey(x => x.Id); e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.PaymentReference).IsUnique(); e.HasIndex(x => new { x.WalletId, x.Status });
            e.HasOne<Wallet>().WithMany().HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AgentFundingConsent>(e =>
        {
            e.ToTable("AgentFundingConsents"); e.HasKey(x => x.Id);
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.AgentId, x.CustomerId, x.Reference }).IsUnique();
            e.HasIndex(x => new { x.AgentId, x.CustomerId, x.RevokedAt });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Biller>(e =>
        {
            e.ToTable("Billers"); e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(30).IsRequired(); e.HasIndex(x => x.Code).IsUnique();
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
            e.HasKey(x => x.Id); e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.BillerId, x.Code }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.Category).HasMaxLength(15).IsRequired();
            e.Property(x => x.AmountMode).HasMaxLength(15).IsRequired();
            e.Property(x => x.MinimumAmount).HasPrecision(18, 2); e.Property(x => x.MaximumAmount).HasPrecision(18, 2);
            e.HasMany(x => x.RequiredFields).WithOne().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.Navigation(x => x.RequiredFields).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<BillerServiceField>(e =>
        {
            e.ToTable("BillerServiceFields"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ServiceId, x.Key }).IsUnique();
            e.Property(x => x.Key).HasMaxLength(40).IsRequired(); e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.DataType).HasMaxLength(15).IsRequired(); e.Property(x => x.ValidationPattern).HasMaxLength(200);
            e.Property(x => x.SortOrder).HasConversion<byte>();
        });
        modelBuilder.Entity<BillerCallbackInboxRecord>(e =>
        {
            e.ToTable("BillerCallbackInbox"); e.HasKey(x => x.Id);
            e.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Outcome).HasMaxLength(10).IsRequired();
            e.Property(x => x.ReasonCode).HasMaxLength(50);
            e.Property(x => x.DeduplicationKey).HasColumnType("binary(32)").IsRequired();
            e.HasIndex(x => x.DeduplicationKey).IsUnique();
            e.Property(x => x.ProcessingDisposition).HasMaxLength(30).IsRequired();
        });
    }
}

public sealed class AgentFundingConsent
{
    private AgentFundingConsent() { }
    public Guid Id { get; private set; }
    public Guid AgentId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public DateTimeOffset GrantedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
}
