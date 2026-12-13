using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612110001_BillerCatalog")]
public sealed class BillerCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Billers", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            ProtocolType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            ResponseMode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            AdapterKey = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
            RequestTimeoutSeconds = table.Column<byte>(type: "tinyint", nullable: false),
            IsActive = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Billers", x => x.Id));

        migrationBuilder.CreateTable("BillerServices", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Category = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            AmountMode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            MinimumAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            MaximumAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            IsActive = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_BillerServices", x => x.Id);
            table.CheckConstraint("CK_BillerServices_MinimumAmount_NonNegative", "[MinimumAmount] >= 0");
            table.CheckConstraint("CK_BillerServices_MaximumAmount_GreaterThanMinimum", "[MaximumAmount] > [MinimumAmount]");
            table.ForeignKey("FK_BillerServices_Billers_BillerId", x => x.BillerId, "Billers", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("BillerServiceFields", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Key = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            DataType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
            IsRequired = table.Column<bool>(type: "bit", nullable: false),
            ValidationPattern = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
            SortOrder = table.Column<byte>(type: "tinyint", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_BillerServiceFields", x => x.Id);
            table.ForeignKey("FK_BillerServiceFields_BillerServices_ServiceId", x => x.ServiceId, "BillerServices", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable("BillerCallbackInbox", table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Outcome = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
            ReasonCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
            DeduplicationKey = table.Column<byte[]>(type: "binary(32)", nullable: false),
            ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ProcessingDisposition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_BillerCallbackInbox", x => x.Id));

        migrationBuilder.CreateIndex("IX_Billers_Code", "Billers", "Code", unique: true);
        migrationBuilder.CreateIndex("IX_BillerServices_BillerId_Code", "BillerServices", new[] { "BillerId", "Code" }, unique: true);
        migrationBuilder.CreateIndex("IX_BillerServices_BillerId", "BillerServices", "BillerId");
        migrationBuilder.CreateIndex("IX_BillerServiceFields_ServiceId_Key", "BillerServiceFields", new[] { "ServiceId", "Key" }, unique: true);
        migrationBuilder.CreateIndex("IX_BillerServiceFields_ServiceId", "BillerServiceFields", "ServiceId");
        migrationBuilder.CreateIndex("IX_BillerCallbackInbox_DeduplicationKey", "BillerCallbackInbox", "DeduplicationKey", unique: true);

        migrationBuilder.InsertData(
         table: "Billers",
         columns: new[]
         {
            "Id", "Code", "Name", "ProtocolType",
            "ResponseMode", "AdapterKey", "RequestTimeoutSeconds", "IsActive"
         },
         values: new object[,]
         {
            { Guid.Parse("10000000-0000-0000-0000-000000000001"), "ELECTROCO", "ElectroCo", "REST/JSON", "Immediate", "ElectroCo", (byte)10, true },
            { Guid.Parse("10000000-0000-0000-0000-000000000002"), "AQUACO", "AquaCo", "SOAP/XML", "Immediate", "AquaCo", (byte)10, true },
            { Guid.Parse("10000000-0000-0000-0000-000000000003"), "TOPUPNET", "TopUpNet", "REST/JSON", "Callback", "TopUpNet", (byte)10, true }
         },
         columnTypes: new[]
         {
            "uniqueidentifier", "nvarchar(30)", "nvarchar(100)",
            "nvarchar(15)", "nvarchar(15)", "nvarchar(60)", "tinyint", "bit"
         });
        migrationBuilder.InsertData(
          table: "BillerServices",
          columns: new[]
          {
            "Id", "BillerId", "Code", "Name", "Category",
            "AmountMode", "MinimumAmount", "MaximumAmount", "IsActive"
          },
          values: new object[,]
          {
            { Guid.Parse("20000000-0000-0000-0000-000000000001"), Guid.Parse("10000000-0000-0000-0000-000000000001"), "ELECTRICITY", "Electricity bill", "Utility", "BillAmount", 5m, 10000m, true },
            { Guid.Parse("20000000-0000-0000-0000-000000000002"), Guid.Parse("10000000-0000-0000-0000-000000000002"), "WATER", "Water bill", "Utility", "BillAmount", 5m, 10000m, true },
            { Guid.Parse("20000000-0000-0000-0000-000000000003"), Guid.Parse("10000000-0000-0000-0000-000000000003"), "MOBILE", "Mobile top-up", "Mobile", "CustomerAmount", 5m, 10000m, true }
          },
          columnTypes: new[]
          {
            "uniqueidentifier", "uniqueidentifier", "nvarchar(40)",
            "nvarchar(100)", "nvarchar(15)", "nvarchar(15)",
            "decimal(18,2)", "decimal(18,2)", "bit"
          });
        migrationBuilder.InsertData(
        table: "BillerServiceFields",
        columns: new[]
        {
            "Id", "ServiceId", "Key", "DisplayName",
            "DataType", "IsRequired", "ValidationPattern", "SortOrder"
        },
        values: new object[,]
        {
            { Guid.Parse("30000000-0000-0000-0000-000000000001"), Guid.Parse("20000000-0000-0000-0000-000000000001"), "meterNumber", "Meter number", "String", true, "^[0-9]{4,20}$", (byte)1 },
            { Guid.Parse("30000000-0000-0000-0000-000000000002"), Guid.Parse("20000000-0000-0000-0000-000000000002"), "accountNumber", "Water account number", "String", true, "^[A-Za-z0-9-]{4,40}$", (byte)1 },
            { Guid.Parse("30000000-0000-0000-0000-000000000003"), Guid.Parse("20000000-0000-0000-0000-000000000003"), "phoneNumber", "Mobile number", "Phone", true, "^(\\+?20|0)?1[0125][0-9]{8}$", (byte)1 }
        },
        columnTypes: new[]
        {
            "uniqueidentifier", "uniqueidentifier", "nvarchar(40)",
            "nvarchar(100)", "nvarchar(15)", "bit",
            "nvarchar(200)", "tinyint"
        });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("BillerServiceFields");
        migrationBuilder.DropTable("BillerCallbackInbox");
        migrationBuilder.DropTable("BillerServices");
        migrationBuilder.DropTable("Billers");
    }
}
