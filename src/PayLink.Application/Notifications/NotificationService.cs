using System.Globalization;
using PayLink.Application.Persistence;
using PayLink.Domain.Notifications;

namespace PayLink.Application.Notifications;

/// <summary>
/// Turns a payment outcome into customer messages. A customer with an e-mail contact gets e-mail and push,
/// a customer with a phone contact gets SMS and push. Delivery problems never reach the payment.
/// </summary>
public sealed class NotificationService(
    INotificationRepository notifications,
    IAccountRepository accounts,
    IEnumerable<INotificationProvider> providers,
    NotificationRetryService retry,
    TimeProvider timeProvider) : INotificationService
{
    public async Task<IReadOnlyList<NotificationMessage>> NotifyPaymentOutcomeAsync(PaymentOutcomeEvent paymentEvent, CancellationToken cancellationToken = default)
    {
        var kind = KindName(paymentEvent.Kind);
        // The same event can arrive twice (an idempotent payment replay, a callback retry). Send it once.
        if (await notifications.ExistsAsync(paymentEvent.PaymentReference, kind, cancellationToken))
        {
            return await notifications.ListForPaymentAsync(paymentEvent.PaymentReference, cancellationToken);
        }

        var customer = await accounts.GetCustomerAsync(paymentEvent.CustomerId, cancellationToken);
        if (customer is null)
        {
            return [];
        }

        var text = BuildText(paymentEvent);
        var now = timeProvider.GetUtcNow();
        var created = new List<NotificationMessage>();
        var contactIsEmail = customer.ContactIdentifier.Contains('@');
        created.Add(new NotificationMessage(Guid.NewGuid(), customer.Id, paymentEvent.PaymentReference, kind,
            contactIsEmail ? NotificationChannel.Email : NotificationChannel.Sms, customer.ContactIdentifier, text, now));
        created.Add(new NotificationMessage(Guid.NewGuid(), customer.Id, paymentEvent.PaymentReference, kind,
            NotificationChannel.Push, customer.Id.ToString(), text, now));

        // Save the requests first, so a crash while sending still leaves a record.
        foreach (var message in created)
        {
            notifications.Add(message);
        }

        await notifications.SaveChangesAsync(cancellationToken);

        foreach (var message in created)
        {
            await retry.DeliverAsync(message, providers.FirstOrDefault(x => x.Channel == message.Channel), cancellationToken);
        }

        await notifications.SaveChangesAsync(cancellationToken);
        return created;
    }

    public Task<IReadOnlyList<NotificationMessage>> ListForPaymentAsync(string paymentReference, CancellationToken cancellationToken = default)
        => notifications.ListForPaymentAsync(paymentReference, cancellationToken);

    public static string KindName(PaymentOutcomeKind kind) => kind switch
    {
        PaymentOutcomeKind.Completed => "completed",
        PaymentOutcomeKind.Failed => "failed",
        _ => "processing"
    };

    public static string BuildText(PaymentOutcomeEvent paymentEvent)
    {
        var amount = paymentEvent.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture);
        return paymentEvent.Kind switch
        {
            PaymentOutcomeKind.Completed => $"Your payment of {amount} EGP was completed. Reference {paymentEvent.PaymentReference}.",
            PaymentOutcomeKind.Failed => $"Your payment of {amount} EGP failed" +
                (string.IsNullOrWhiteSpace(paymentEvent.Reason) ? "" : $": {paymentEvent.Reason}") +
                $". The money is back in your wallet. Reference {paymentEvent.PaymentReference}.",
            _ => $"Your payment of {amount} EGP is being processed. We will tell you the result. Reference {paymentEvent.PaymentReference}."
        };
    }
}
