namespace PayLink.Domain.Support;

public enum SupportTicketStatus { Open, InProgress, Resolved, Closed }

public sealed class SupportTicket
{
    private SupportTicket() { }

    public SupportTicket(Guid id, Guid customerId, string category, string subject, string message, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty)
        {
            throw new ArgumentException("Ticket and customer identifiers are required.");
        }

        Id = id;
        CustomerId = customerId;
        Category = Required(category, 40, nameof(category));
        Subject = Required(subject, 120, nameof(subject));
        Message = Required(message, 4000, nameof(message));
        CreatedAt = createdAt;
        Status = SupportTicketStatus.Open;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public SupportTicketStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private static string Required(string value, int maxLength, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"{parameter} is required and must be at most {maxLength} characters.", parameter);
        }

        return value.Trim();
    }
}
