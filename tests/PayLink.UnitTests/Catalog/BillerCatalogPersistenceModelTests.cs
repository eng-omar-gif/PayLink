using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Catalog;
using PayLink.Infrastructure.Persistence;

namespace PayLink.UnitTests.Catalog;

public sealed class BillerCatalogPersistenceModelTests
{
    [Fact]
    public void CatalogModel_UsesUniqueCatalogKeysAndExactDecimalAmountColumns()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlServer("Server=localhost;Database=PayLink;User Id=sa;Password=not-a-real-password;TrustServerCertificate=True")
            .Options;
        using var context = new PayLinkDbContext(options);
        var biller = context.Model.FindEntityType(typeof(Biller))!;
        var service = context.Model.FindEntityType(typeof(BillerService))!;
        var inbox = context.Model.FindEntityType(typeof(PayLink.Infrastructure.Integrations.BillerCallbackInboxRecord))!;

        Assert.Contains(biller.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(Biller.Code));
        Assert.Contains(service.GetIndexes(), index => index.IsUnique && index.Properties.Select(property => property.Name).SequenceEqual([nameof(BillerService.BillerId), nameof(BillerService.Code)]));
        Assert.Equal("decimal(18,2)", service.FindProperty(nameof(BillerService.MinimumAmount))!.GetColumnType());
        Assert.Contains(inbox.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(PayLink.Infrastructure.Integrations.BillerCallbackInboxRecord.DeduplicationKey));
    }
}
