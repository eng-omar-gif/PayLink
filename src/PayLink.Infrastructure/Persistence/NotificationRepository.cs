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

    public async Task<IReadOnlyList<NotificationMessage>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken)
        => await db.NotificationMessages.AsNoTracking().Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);

    public async Task<bool> MarkReadAsync(Guid customerId, Guid notificationId, CancellationToken cancellationToken)
    {
        var message = await db.NotificationMessages.SingleOrDefaultAsync(x => x.CustomerId == customerId && x.Id == notificationId, cancellationToken);
        if (message is null)
        {
            return false;
        }

        var related = await db.NotificationMessages.Where(x => x.CustomerId == customerId
            && x.PaymentReference == message.PaymentReference && x.EventKind == message.EventKind && !x.IsRead)
            .ToListAsync(cancellationToken);
        foreach (var item in related)
        {
            item.MarkRead();
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> MarkAllReadAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var messages = await db.NotificationMessages.Where(x => x.CustomerId == customerId && !x.IsRead).ToListAsync(cancellationToken);
        foreach (var message in messages)
        {
            message.MarkRead();
        }

        await db.SaveChangesAsync(cancellationToken);
        return messages.Count;
    }

    public void Add(NotificationMessage message) => db.NotificationMessages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
