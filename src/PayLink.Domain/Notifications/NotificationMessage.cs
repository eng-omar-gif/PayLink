namespace PayLink.Domain.Notifications;

/// <summary>The way a message reaches the customer.</summary>
public enum NotificationChannel
{
    Sms,
    Email,
    Push
}

/// <summary>Pending until delivered, or Undelivered once the retry limit is used up.</summary>
public enum NotificationStatus
{
    Pending,
    Sent,
    Undelivered
}

/// <summary>One message to one customer on one channel, with its delivery outcome.</summary>
public sealed class NotificationMessage
{
    private NotificationMessage() { }

    public NotificationMessage(Guid id, Guid customerId, string paymentReference, string eventKind,
        NotificationChannel channel, string recipient, string content, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || customerId == Guid.Empty)
        {
            throw new ArgumentException("Notification and customer identifiers are required.");
        }

        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            throw new ArgumentException("A payment reference is required.", nameof(paymentReference));
        }

        if (string.IsNullOrWhiteSpace(eventKind))
        {
            throw new ArgumentException("An event kind is required.", nameof(eventKind));
        }

        if (string.IsNullOrWhiteSpace(recipient))
        {
            throw new ArgumentException("A recipient is required.", nameof(recipient));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Message content is required.", nameof(content));
        }

        Id = id;
        CustomerId = customerId;
        PaymentReference = paymentReference.Trim();
        EventKind = eventKind.Trim().ToLowerInvariant();
        Channel = channel;
        Recipient = recipient.Trim();
        Content = content.Trim();
        Status = NotificationStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    /// <summary>"completed", "failed" or "processing". Together with the payment it identifies the message, so repeats are ignored.</summary>
    public string EventKind { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; }
    public string Recipient { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Records one delivery attempt. A successful attempt makes the message Sent.</summary>
    public void RecordAttempt(bool succeeded, string? error, DateTimeOffset at)
    {
        if (Status != NotificationStatus.Pending)
        {
            return;
        }

        Attempts++;
        UpdatedAt = at;
        if (succeeded)
        {
            Status = NotificationStatus.Sent;
            LastError = null;
        }
        else
        {
            LastError = string.IsNullOrWhiteSpace(error) ? "delivery_failed" : error.Trim();
        }
    }

    /// <summary>Gives up after the attempt limit. A message that was already Sent is not changed.</summary>
    public void MarkUndelivered(DateTimeOffset at)
    {
        if (Status != NotificationStatus.Pending)
        {
            return;
        }

        Status = NotificationStatus.Undelivered;
        UpdatedAt = at;
    }

    public void MarkRead() => IsRead = true;
}
