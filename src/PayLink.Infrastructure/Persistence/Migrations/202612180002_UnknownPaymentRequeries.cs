using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612180002_UnknownPaymentRequeries")]
public sealed class UnknownPaymentRequeries : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "StatusRequeryAttemptCount", table: "Payments", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "NextStatusRequeryAt", table: "Payments", type: "datetimeoffset", nullable: true);
        migrationBuilder.Sql("UPDATE [Payments] SET [NextStatusRequeryAt] = DATEADD(minute, 1, [UnknownSince]) WHERE [Status] = N'Unknown' AND [UnknownSince] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "StatusRequeryAttemptCount", table: "Payments");
        migrationBuilder.DropColumn(name: "NextStatusRequeryAt", table: "Payments");
    }
}
