using Microsoft.EntityFrameworkCore;
using PayLink.Application.Notifications;
using PayLink.Domain.Notifications;

namespace PayLink.Infrastructure.Persistence;

public sealed class NotificationRepository(PayLinkDbContext db) : INotificationRepository
{
    public Task<bool> ExistsAsync(string paymentReference, string eventKind, CancellationToken cancellationToken)
        => db.NotificationMessages.AnyAsync(x => x.PaymentReference == paymentReference && x.EventKind == eventKind, cancellationToken);

    public async Task<IReadOnlyList<NotificationMessage>> ListForPaymentAsync(string paymentReference, CancellationToken cancellationToken)
        => await db.NotificationMessages.AsNoTracking().Where(x => x.PaymentReference == paymentReference)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Channel).ToListAsync(cancellationToken);

    public void Add(NotificationMessage message) => db.NotificationMessages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
