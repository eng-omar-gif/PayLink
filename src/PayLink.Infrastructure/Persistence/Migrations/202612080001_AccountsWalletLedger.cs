using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612080001_AccountsWalletLedger")]
public sealed class AccountsWalletLedger : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Customers", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ContactIdentifier = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
            VerificationLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            VerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            VerifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_Customers", x => x.Id));

        migrationBuilder.CreateTable("Wallets", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Currency = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            Revision = table.Column<long>(type: "bigint", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Wallets", x => x.Id);
            table.ForeignKey("FK_Wallets_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("AgentFundingConsents", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            GrantedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_AgentFundingConsents", x => x.Id);
            table.ForeignKey("FK_AgentFundingConsents_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("FundHolds", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            WalletId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_FundHolds", x => x.Id);
            table.CheckConstraint("CK_FundHolds_Amount_Positive", "[Amount] > 0");
            table.ForeignKey("FK_FundHolds_Wallets_WalletId", x => x.WalletId, "Wallets", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("WalletLedgerEntries", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            WalletId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            AvailableDelta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            HeldDelta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
            ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_WalletLedgerEntries", x => x.Id);
            table.CheckConstraint("CK_WalletLedgerEntries_NonZeroDelta", "[AvailableDelta] <> 0 OR [HeldDelta] <> 0");
            table.ForeignKey("FK_WalletLedgerEntries_Wallets_WalletId", x => x.WalletId, "Wallets", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateIndex("IX_Customers_ContactIdentifier", "Customers", "ContactIdentifier", unique: true);
        migrationBuilder.CreateIndex("IX_Wallets_CustomerId", "Wallets", "CustomerId", unique: true);
        migrationBuilder.CreateIndex("IX_AgentFundingConsents_CustomerId", "AgentFundingConsents", "CustomerId");
        migrationBuilder.CreateIndex("IX_AgentFundingConsents_AgentId_CustomerId_Reference", "AgentFundingConsents", new[] { "AgentId", "CustomerId", "Reference" }, unique: true);
        migrationBuilder.CreateIndex("IX_AgentFundingConsents_AgentId_CustomerId_RevokedAt", "AgentFundingConsents", new[] { "AgentId", "CustomerId", "RevokedAt" });
        migrationBuilder.CreateIndex("IX_FundHolds_PaymentReference", "FundHolds", "PaymentReference", unique: true);
        migrationBuilder.CreateIndex("IX_FundHolds_WalletId_Status", "FundHolds", new[] { "WalletId", "Status" });
        migrationBuilder.CreateIndex("IX_WalletLedgerEntries_Reference_Type", "WalletLedgerEntries", new[] { "Reference", "Type" }, unique: true);
        migrationBuilder.CreateIndex("IX_WalletLedgerEntries_WalletId_CreatedAt", "WalletLedgerEntries", new[] { "WalletId", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("AgentFundingConsents");
        migrationBuilder.DropTable("FundHolds");
        migrationBuilder.DropTable("WalletLedgerEntries");
        migrationBuilder.DropTable("Wallets");
        migrationBuilder.DropTable("Customers");
    }
}
