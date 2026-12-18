using PayLink.Domain.Notifications;

namespace PayLink.Application.Notifications;

public enum PaymentOutcomeKind
{
    Completed,
    Failed,
    Processing
}

/// <summary>
/// What the payment module tells the rest of the system. The payment module publishes it; Notifications consumes it.
/// </summary>
public sealed record PaymentOutcomeEvent(string PaymentReference, Guid CustomerId, PaymentOutcomeKind Kind,
    decimal TotalAmount, string? Reason, DateTimeOffset OccurredAt);

/// <summary>Creates notification requests for payment outcomes and records how delivery went.</summary>
public interface INotificationService
{
    /// <summary>Builds the SMS/email and push messages for the event, delivers them with bounded retries and stores the result. A repeated event creates nothing new.</summary>
    Task<IReadOnlyList<NotificationMessage>> NotifyPaymentOutcomeAsync(PaymentOutcomeEvent paymentEvent, CancellationToken cancellationToken = default);

    /// <summary>Every notification sent for one payment, for support.</summary>
    Task<IReadOnlyList<NotificationMessage>> ListForPaymentAsync(string paymentReference, CancellationToken cancellationToken = default);
}

public sealed record NotificationSendResult(bool Succeeded, string? Error = null);

/// <summary>One delivery channel (SMS, email or push). The mock provider implements it for now.</summary>
public interface INotificationProvider
{
    NotificationChannel Channel { get; }
    Task<NotificationSendResult> SendAsync(string recipient, string content, CancellationToken cancellationToken);
}

public interface INotificationRepository
{
    Task<bool> ExistsAsync(string paymentReference, string eventKind, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationMessage>> ListForPaymentAsync(string paymentReference, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationMessage>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken);
    Task<bool> MarkReadAsync(Guid customerId, Guid notificationId, CancellationToken cancellationToken);
    Task<int> MarkAllReadAsync(Guid customerId, CancellationToken cancellationToken);
    void Add(NotificationMessage message);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Lets the payment module announce an outcome without knowing who listens. It must never throw.</summary>
public interface IPaymentEventPublisher
{
    void Publish(PaymentOutcomeEvent paymentEvent);
}
