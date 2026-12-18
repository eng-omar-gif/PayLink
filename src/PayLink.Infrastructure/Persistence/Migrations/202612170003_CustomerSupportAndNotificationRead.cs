using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612170003_CustomerSupportAndNotificationRead")]
public sealed class CustomerSupportAndNotificationRead : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsRead", table: "NotificationMessages", type: "bit", nullable: false, defaultValue: false);

        migrationBuilder.CreateTable(
            name: "SupportTickets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Category = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportTickets", x => x.Id);
                table.ForeignKey("FK_SupportTickets_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_SupportTickets_CustomerId_CreatedAt", "SupportTickets", new[] { "CustomerId", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("SupportTickets");
        migrationBuilder.DropColumn("IsRead", "NotificationMessages");
    }
}
