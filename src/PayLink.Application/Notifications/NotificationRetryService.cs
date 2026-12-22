using PayLink.Domain.Notifications;

namespace PayLink.Application.Notifications;

/// <summary>How many times a message is tried and how long to wait between tries.</summary>
// Requirement: one initial delivery attempt plus at most three retries.
public sealed record NotificationRetrySettings(int MaxAttempts = 4, TimeSpan? DelayBetweenAttempts = null);

/// <summary>Sends one message with a bounded number of attempts. After the last failed attempt the message is Undelivered.</summary>
public sealed class NotificationRetryService(NotificationRetrySettings settings, TimeProvider timeProvider)
{
    public async Task DeliverAsync(NotificationMessage message, INotificationProvider? provider, CancellationToken cancellationToken = default)
    {
        var maxAttempts = Math.Max(1, settings.MaxAttempts);
        var delay = settings.DelayBetweenAttempts ?? TimeSpan.Zero;
        if (provider is null)
        {
            message.RecordAttempt(false, "no_provider_for_channel", timeProvider.GetUtcNow());
            message.MarkUndelivered(timeProvider.GetUtcNow());
            return;
        }

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            NotificationSendResult result;
            try
            {
                result = await provider.SendAsync(message.Recipient, message.Content, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                result = new NotificationSendResult(false, exception.Message);
            }

            message.RecordAttempt(result.Succeeded, result.Error, timeProvider.GetUtcNow());
            if (result.Succeeded)
            {
                return;
            }

            if (attempt < maxAttempts && delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }
        }

        message.MarkUndelivered(timeProvider.GetUtcNow());
    }
}
