using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612170002_CustomerContactDetails")]
public sealed class CustomerContactDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "EmailAddress", table: "Customers", type: "nvarchar(254)", maxLength: 254, nullable: true);
        migrationBuilder.AddColumn<string>(name: "PhoneNumber", table: "Customers", type: "nvarchar(32)", maxLength: 32, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "EmailAddress", table: "Customers");
        migrationBuilder.DropColumn(name: "PhoneNumber", table: "Customers");
    }
}
