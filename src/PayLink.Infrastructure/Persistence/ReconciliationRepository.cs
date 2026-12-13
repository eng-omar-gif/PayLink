using Microsoft.EntityFrameworkCore;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Reconciliation;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Reads payments for reconciliation (read only) and stores the differences found.</summary>
public sealed class ReconciliationRepository(PayLinkDbContext db) : IReconciliationRepository
{
    public async Task<IReadOnlyList<PaymentSnapshot>> ListPaymentsAsync(Guid billerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
        => await db.Payments.AsNoTracking().Where(x => x.BillerId == billerId && x.CreatedAt >= from && x.CreatedAt < to)
            .Select(x => new PaymentSnapshot(x.Id, x.CustomerId, x.Reference, x.Status, x.PrincipalAmount)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PaymentSnapshot>> FindPaymentsAsync(Guid billerId, IReadOnlyCollection<string> references, CancellationToken cancellationToken)
        => await db.Payments.AsNoTracking().Where(x => x.BillerId == billerId && references.Contains(x.Reference))
            .Select(x => new PaymentSnapshot(x.Id, x.CustomerId, x.Reference, x.Status, x.PrincipalAmount)).ToListAsync(cancellationToken);

    public Task<bool> DifferenceExistsAsync(Guid billerId, DateOnly businessDate, DifferenceKind kind, string paymentReference, CancellationToken cancellationToken)
        => db.ReconciliationDifferences.AnyAsync(x => x.BillerId == billerId && x.BusinessDate == businessDate && x.Kind == kind && x.PaymentReference == paymentReference, cancellationToken);

    public void AddDifference(ReconciliationDifference difference) => db.ReconciliationDifferences.Add(difference);

    public Task<ReconciliationDifference?> GetDifferenceAsync(Guid differenceId, CancellationToken cancellationToken)
        => db.ReconciliationDifferences.SingleOrDefaultAsync(x => x.Id == differenceId, cancellationToken);

    public async Task<IReadOnlyList<ReconciliationDifference>> ListDifferencesAsync(ReviewStatus? status, CancellationToken cancellationToken)
        => await db.ReconciliationDifferences.AsNoTracking().Where(x => status == null || x.ReviewStatus == status)
            .OrderByDescending(x => x.BusinessDate).ThenBy(x => x.BillerCode).ThenBy(x => x.PaymentReference).ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
