using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Stores deduplicated callback receipts and their processing result.</summary>
public sealed class BillerCallbackInboxRepository(PayLinkDbContext db) : IBillerCallbackInboxRepository
{
    /// <inheritdoc />
    public async Task<CallbackInboxRegistration> RegisterAsync(TopUpNetCallback callback, byte[] deduplicationKey, DateTimeOffset receivedAt, CancellationToken cancellationToken)
    {
        db.BillerCallbackInbox.Add(new(Guid.NewGuid(), callback, deduplicationKey, receivedAt));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return CallbackInboxRegistration.New;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            var existing = await db.BillerCallbackInbox.AsNoTracking().SingleAsync(x => x.DeduplicationKey == deduplicationKey, cancellationToken);
            return existing.ProcessedAt.HasValue ? CallbackInboxRegistration.AlreadyProcessed : CallbackInboxRegistration.PendingRetry;
        }
    }

    /// <inheritdoc />
    public async Task MarkProcessedAsync(byte[] deduplicationKey, TopUpNetCallbackDisposition disposition, DateTimeOffset processedAt, CancellationToken cancellationToken)
    {
        var entry = await db.BillerCallbackInbox.SingleAsync(x => x.DeduplicationKey == deduplicationKey, cancellationToken);
        entry.MarkProcessed(disposition, processedAt);
        await db.SaveChangesAsync(cancellationToken);
    }
}
