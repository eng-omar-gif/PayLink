using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612130001_NotificationsReconciliation")]
public sealed class NotificationsReconciliation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("NotificationMessages", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            EventKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            Channel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
            Recipient = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            Content = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
            Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            Attempts = table.Column<int>(type: "int", nullable: false),
            LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_NotificationMessages", x => x.Id);
            table.ForeignKey("FK_NotificationMessages_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("ReconciliationDifferences", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
            Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            PayLinkStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
            PayLinkAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
            SettlementStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
            SettlementAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
            Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
            ReviewStatus = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            ReviewedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ReconciliationDifferences", x => x.Id);
            table.ForeignKey("FK_ReconciliationDifferences_Billers_BillerId", x => x.BillerId, "Billers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateIndex("IX_NotificationMessages_PaymentReference_EventKind_Channel", "NotificationMessages", new[] { "PaymentReference", "EventKind", "Channel" }, unique: true);
        migrationBuilder.CreateIndex("IX_NotificationMessages_CustomerId_CreatedAt", "NotificationMessages", new[] { "CustomerId", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_ReconciliationDifferences_BillerId_BusinessDate_Kind_PaymentReference", "ReconciliationDifferences", new[] { "BillerId", "BusinessDate", "Kind", "PaymentReference" }, unique: true);
        migrationBuilder.CreateIndex("IX_ReconciliationDifferences_ReviewStatus_BusinessDate", "ReconciliationDifferences", new[] { "ReviewStatus", "BusinessDate" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("NotificationMessages");
        migrationBuilder.DropTable("ReconciliationDifferences");
    }
}
