using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;
using PayLink.Domain.Payments;

namespace PayLink.Infrastructure.Persistence;

public sealed class RefundRepository(PayLinkDbContext db) : IRefundRepository
{
    public Task<PaymentRefundRequest?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken)
        => db.RefundRequests.SingleOrDefaultAsync(x => x.PaymentId == paymentId, cancellationToken);

    public Task<PaymentRefundRequest?> GetByIdAsync(Guid refundId, CancellationToken cancellationToken)
        => db.RefundRequests.SingleOrDefaultAsync(x => x.Id == refundId, cancellationToken);

    public async Task<IReadOnlyList<PaymentRefundRequest>> ListPendingAsync(CancellationToken cancellationToken)
        => await db.RefundRequests.AsNoTracking().Where(x => x.Status == PaymentRefundStatus.Pending)
            .OrderBy(x => x.CreatedAt).Take(200).ToListAsync(cancellationToken);

    public void Add(PaymentRefundRequest request) => db.RefundRequests.Add(request);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            foreach (var entry in db.ChangeTracker.Entries<PaymentRefundRequest>().Where(x => x.State == EntityState.Added).ToList())
            {
                entry.State = EntityState.Detached;
            }

            throw new PersistenceConflictException(exception);
        }
    }
}
