using Microsoft.EntityFrameworkCore;
using PayLink.Application.Catalog;
using PayLink.Domain.Catalog;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Persists catalog aggregates and loads their services and required fields.</summary>
public sealed class BillerCatalogRepository(PayLinkDbContext db) : IBillerCatalogRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Biller>> ListAsync(CancellationToken cancellationToken)
        => await db.Billers.AsNoTracking().Include(x => x.Services).ThenInclude(x => x.RequiredFields).ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Biller?> GetByCodeAsync(string code, CancellationToken cancellationToken)
        => db.Billers.Include(x => x.Services).ThenInclude(x => x.RequiredFields)
            .SingleOrDefaultAsync(x => x.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    /// <inheritdoc />
    public void Add(Biller biller) => db.Billers.Add(biller);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
