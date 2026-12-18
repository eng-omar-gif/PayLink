using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using PayLink.Application.Persistence;
using PayLink.Application.Payments;
using PayLink.Domain.Payments;
using PayLink.Domain.Wallet;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Persists payment quotes, lifecycle history, and permanent idempotency bindings.</summary>
public sealed class PaymentRepository(PayLinkDbContext db) : IPaymentRepository
{
    public Task<PaymentQuote?> GetQuoteAsync(Guid quoteId, CancellationToken cancellationToken)
        => db.PaymentQuotes.SingleOrDefaultAsync(x => x.Id == quoteId, cancellationToken);

    public async Task AddQuoteAsync(PaymentQuote quote, CancellationToken cancellationToken)
    {
        db.PaymentQuotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<IdempotencyRecord?> GetIdempotencyAsync(Guid customerId, string operation, string key, CancellationToken cancellationToken)
        => db.IdempotencyRecords.SingleOrDefaultAsync(x => x.CustomerId == customerId && x.OperationType == operation && x.Key == key, cancellationToken);

    public Task<Payment?> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken)
        => db.Payments.Include(x => x.History).SingleOrDefaultAsync(x => x.Id == paymentId, cancellationToken);

    public async Task ReloadPaymentAsync(Payment payment, CancellationToken cancellationToken)
        => await db.Entry(payment).ReloadAsync(cancellationToken);

    public Task<Payment?> GetByReferenceAsync(string reference, CancellationToken cancellationToken)
        => db.Payments.Include(x => x.History).SingleOrDefaultAsync(x => x.Reference == reference, cancellationToken);

    public Task<Payment?> GetPersistedByReferenceAsync(string reference, CancellationToken cancellationToken)
        => db.Payments.AsNoTracking().Include(x => x.History).SingleOrDefaultAsync(x => x.Reference == reference, cancellationToken);

    public async Task<IReadOnlyList<AdminPaymentSummary>> ListRecentForAdminAsync(int take, CancellationToken cancellationToken)
        => await (from payment in db.Payments.AsNoTracking()
                  join biller in db.Billers.AsNoTracking() on payment.BillerId equals biller.Id
                  join service in db.BillerServices.AsNoTracking() on payment.ServiceId equals service.Id
                  orderby payment.CreatedAt descending
                  select new AdminPaymentSummary(payment.Id, payment.Reference, payment.CustomerId,
                      biller.Code, service.Code, payment.Status, payment.PrincipalAmount, payment.FeeAmount,
                      payment.TotalAmount, payment.Currency,
                      db.FundHolds.Where(hold => hold.PaymentReference == payment.Reference)
                          .Select(hold => (HoldStatus?)hold.Status).FirstOrDefault(), payment.FailureReason,
                      payment.History.Where(change => change.To == payment.Status)
                          .OrderByDescending(change => change.ChangedAt).Select(change => change.Reason).FirstOrDefault(),
                      payment.CreatedAt, payment.UpdatedAt))
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken);

    public async Task<decimal> GetDailyPrincipalExposureAsync(Guid customerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
        => await db.Payments.AsNoTracking().Where(x => x.CustomerId == customerId && x.CreatedAt >= from && x.CreatedAt < to &&
                (x.Status == PaymentState.FundsHeld || x.Status == PaymentState.SentToBiller || x.Status == PaymentState.Unknown || x.Status == PaymentState.Completed))
            .SumAsync(x => (decimal?)x.PrincipalAmount, cancellationToken) ?? 0m;

    public Task<int> CountDistinctAttemptsSinceAsync(Guid customerId, DateTimeOffset since, CancellationToken cancellationToken)
        => db.Payments.CountAsync(x => x.CustomerId == customerId && x.CreatedAt >= since, cancellationToken);

    public async Task<DateTimeOffset?> GetVelocityBlockExpiryAsync(Guid customerId, DateTimeOffset at, CancellationToken cancellationToken)
        => await db.PaymentVelocityBlocks.AsNoTracking().Where(x => x.CustomerId == customerId && x.StartsAt <= at && x.ExpiresAt > at)
            .OrderByDescending(x => x.ExpiresAt).Select(x => (DateTimeOffset?)x.ExpiresAt).FirstOrDefaultAsync(cancellationToken);

    public async Task AddVelocityBlockAsync(PaymentVelocityBlock block, CancellationToken cancellationToken)
    {
        db.PaymentVelocityBlocks.Add(block);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CreatePaymentAsync(Payment payment, IdempotencyRecord idempotency, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            db.Payments.Add(payment);
            db.IdempotencyRecords.Add(idempotency);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            throw new InvalidOperationException("Idempotency key or payment reference already exists.", exception);
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException exception)
        {
            var conflictingEntities = exception.Entries
                .Select(entry => entry.Metadata.ClrType.Name)
                .Distinct()
                .ToArray();
            throw new PaymentConcurrencyException(exception, conflictingEntities);
        }
    }
}
