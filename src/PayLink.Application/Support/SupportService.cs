using PayLink.Domain.Support;

namespace PayLink.Application.Support;

public sealed class SupportService(ISupportTicketRepository tickets, TimeProvider clock) : ISupportService
{
    public async Task<SupportTicketDto> CreateAsync(Guid customerId, CreateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = new SupportTicket(Guid.NewGuid(), customerId, request.Category, request.Subject, request.Message, clock.GetUtcNow());
        await tickets.AddAsync(ticket, cancellationToken);
        return Map(ticket);
    }

    public async Task<IReadOnlyList<SupportTicketDto>> ListAsync(Guid customerId, CancellationToken cancellationToken)
        => (await tickets.ListForCustomerAsync(customerId, cancellationToken)).Select(Map).ToArray();

    private static SupportTicketDto Map(SupportTicket ticket)
        => new(ticket.Id, ticket.Category, ticket.Subject, ticket.Message, ticket.Status, ticket.CreatedAt);
}
