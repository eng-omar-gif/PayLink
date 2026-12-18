using PayLink.Domain.Support;

namespace PayLink.Application.Support;

public sealed record CreateSupportTicketRequest(string Category, string Subject, string Message);
public sealed record SupportTicketDto(Guid TicketId, string Category, string Subject, string Message, SupportTicketStatus Status, DateTimeOffset CreatedAt);

public interface ISupportTicketRepository
{
    Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken);
    Task<IReadOnlyList<SupportTicket>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken);
}

public interface ISupportService
{
    Task<SupportTicketDto> CreateAsync(Guid customerId, CreateSupportTicketRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<SupportTicketDto>> ListAsync(Guid customerId, CancellationToken cancellationToken);
}
