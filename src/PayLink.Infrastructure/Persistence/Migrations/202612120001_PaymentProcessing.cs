using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612120001_PaymentProcessing")]
public sealed class PaymentProcessing : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("PaymentQuotes", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            ServiceCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            AdapterKey = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
            PrincipalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            BaseFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            PromotionDiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            FeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            FeeRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            PromotionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            CustomerInputsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
            BillerInquiryReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            AcceptedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_PaymentQuotes", x => x.Id);
            table.ForeignKey("FK_PaymentQuotes_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_PaymentQuotes_Billers_BillerId", x => x.BillerId, "Billers", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_PaymentQuotes_BillerServices_ServiceId", x => x.ServiceId, "BillerServices", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("Payments", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            QuoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            PrincipalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            FeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            Currency = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: false),
            Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            IdempotencyKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            WalletHoldReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            BillerTransactionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            FailureReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UnknownSince = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Payments", x => x.Id);
            table.ForeignKey("FK_Payments_PaymentQuotes_QuoteId", x => x.QuoteId, "PaymentQuotes", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_Payments_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_Payments_Billers_BillerId", x => x.BillerId, "Billers", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_Payments_BillerServices_ServiceId", x => x.ServiceId, "BillerServices", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("IdempotencyRecords", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            OperationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            RequestFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
            PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            OriginalResult = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
            Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_IdempotencyRecords", x => x.Id);
            table.ForeignKey("FK_IdempotencyRecords_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("PaymentStatusHistory", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            From = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
            To = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_PaymentStatusHistory", x => x.Id);
            table.ForeignKey("FK_PaymentStatusHistory_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("PaymentVelocityBlocks", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            StartsAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_PaymentVelocityBlocks", x => x.Id);
            table.ForeignKey("FK_PaymentVelocityBlocks_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateIndex("IX_PaymentQuotes_CustomerId_CreatedAt", "PaymentQuotes", new[] { "CustomerId", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_PaymentQuotes_BillerId", "PaymentQuotes", "BillerId");
        migrationBuilder.CreateIndex("IX_PaymentQuotes_ServiceId", "PaymentQuotes", "ServiceId");
        migrationBuilder.CreateIndex("IX_Payments_Reference", "Payments", "Reference", unique: true);
        migrationBuilder.CreateIndex("IX_Payments_CustomerId_Status_CreatedAt", "Payments", new[] { "CustomerId", "Status", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_Payments_CustomerId_CreatedAt", "Payments", new[] { "CustomerId", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_Payments_BillerId_BillerTransactionReference", "Payments", new[] { "BillerId", "BillerTransactionReference" });
        migrationBuilder.CreateIndex("IX_Payments_QuoteId", "Payments", "QuoteId", unique: true, filter: "[QuoteId] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_Payments_CustomerId", "Payments", "CustomerId");
        migrationBuilder.CreateIndex("IX_Payments_BillerId", "Payments", "BillerId");
        migrationBuilder.CreateIndex("IX_Payments_ServiceId", "Payments", "ServiceId");
        migrationBuilder.CreateIndex("IX_PaymentStatusHistory_PaymentId_ChangedAt", "PaymentStatusHistory", new[] { "PaymentId", "ChangedAt" });
        migrationBuilder.CreateIndex("IX_IdempotencyRecords_CustomerId_OperationType_Key", "IdempotencyRecords", new[] { "CustomerId", "OperationType", "Key" }, unique: true);
        migrationBuilder.CreateIndex("IX_IdempotencyRecords_PaymentId", "IdempotencyRecords", "PaymentId", unique: true, filter: "[PaymentId] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_IdempotencyRecords_CustomerId", "IdempotencyRecords", "CustomerId");
        migrationBuilder.CreateIndex("IX_PaymentVelocityBlocks_CustomerId_ExpiresAt", "PaymentVelocityBlocks", new[] { "CustomerId", "ExpiresAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PaymentStatusHistory");
        migrationBuilder.DropTable("PaymentVelocityBlocks");
        migrationBuilder.DropTable("IdempotencyRecords");
        migrationBuilder.DropTable("Payments");
        migrationBuilder.DropTable("PaymentQuotes");
    }
}
