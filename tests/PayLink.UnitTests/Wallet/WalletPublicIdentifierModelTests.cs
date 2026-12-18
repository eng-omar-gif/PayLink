using Microsoft.EntityFrameworkCore;
using PayLink.Infrastructure.Persistence;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.UnitTests.Wallet;

public sealed class WalletPublicIdentifierModelTests
{
    [Fact]
    public void WalletModel_StoresThePublicIdentifierAsAUniqueSixteenDigitField()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlServer("Server=localhost;Database=PayLink;User Id=sa;Password=not-a-real-password;TrustServerCertificate=True")
            .Options;
        using var context = new PayLinkDbContext(options);
        var wallet = context.Model.FindEntityType(typeof(WalletEntity))!;
        var identifier = wallet.FindProperty(nameof(WalletEntity.PublicIdentifier))!;

        Assert.Equal("char(16)", identifier.GetColumnType());
        Assert.Equal(16, identifier.GetMaxLength());
        Assert.Contains(wallet.GetIndexes(), index => index.IsUnique
            && index.Properties.Single().Name == nameof(WalletEntity.PublicIdentifier));
    }
}
