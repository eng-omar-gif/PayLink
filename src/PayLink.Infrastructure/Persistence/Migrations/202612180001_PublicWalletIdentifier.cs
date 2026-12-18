using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612180001_PublicWalletIdentifier")]
public sealed class PublicWalletIdentifier : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PublicIdentifier",
            table: "Wallets",
            type: "char(16)",
            fixedLength: true,
            maxLength: 16,
            nullable: true);

        // Backfill existing wallets with cryptographically generated, uniformly sampled digits.
        // Each candidate is checked before assignment; the unique index below is the final guard.
        migrationBuilder.Sql("""
            DECLARE @WalletId uniqueidentifier;
            DECLARE @Candidate varchar(16);
            DECLARE @Byte int;
            DECLARE @Index int;
            DECLARE @Attempts int;
            DECLARE WalletCursor CURSOR LOCAL FAST_FORWARD FOR
                SELECT [Id] FROM [Wallets] ORDER BY [Id];

            OPEN WalletCursor;
            FETCH NEXT FROM WalletCursor INTO @WalletId;

            WHILE @@FETCH_STATUS = 0
            BEGIN
                SET @Attempts = 0;
                SET @Candidate = '';

                WHILE @Attempts < 20
                BEGIN
                    SET @Candidate = '';
                    SET @Index = 0;
                    WHILE @Index < 16
                    BEGIN
                        SET @Byte = 250;
                        WHILE @Byte >= 250
                            SET @Byte = CONVERT(int, CRYPT_GEN_RANDOM(1));
                        SET @Candidate = @Candidate + CHAR(48 + (@Byte % 10));
                        SET @Index = @Index + 1;
                    END;

                    IF NOT EXISTS (SELECT 1 FROM [Wallets] WHERE [PublicIdentifier] = @Candidate)
                        BREAK;

                    SET @Attempts = @Attempts + 1;
                END;

                IF @Attempts >= 20
                    THROW 51000, 'Could not generate a unique public wallet identifier.', 1;

                UPDATE [Wallets]
                    SET [PublicIdentifier] = @Candidate
                    WHERE [Id] = @WalletId;

                FETCH NEXT FROM WalletCursor INTO @WalletId;
            END;

            CLOSE WalletCursor;
            DEALLOCATE WalletCursor;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "PublicIdentifier",
            table: "Wallets",
            type: "char(16)",
            fixedLength: true,
            maxLength: 16,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "char(16)",
            oldFixedLength: true,
            oldMaxLength: 16,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Wallets_PublicIdentifier",
            table: "Wallets",
            column: "PublicIdentifier",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Wallets_PublicIdentifier", table: "Wallets");
        migrationBuilder.DropColumn(name: "PublicIdentifier", table: "Wallets");
    }
}
