using Microsoft.EntityFrameworkCore;
using PayLink.Application.Support;
using PayLink.Domain.Support;

namespace PayLink.Infrastructure.Persistence;

public sealed class SupportTicketRepository(PayLinkDbContext db) : ISupportTicketRepository
{
    public async Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SupportTicket>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken)
        => await db.SupportTickets.AsNoTracking().Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
}
