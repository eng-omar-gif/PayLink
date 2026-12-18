using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using PayLink.Application.Notifications;
using PayLink.Domain.Notifications;

namespace PayLink.Infrastructure.Notifications;

/// <summary>Lets a demo or a test make a channel fail, to show retries and the Undelivered result.</summary>
public sealed class MockNotificationSwitches
{
    private readonly ConcurrentDictionary<NotificationChannel, bool> _down = new();

    public bool IsDown(NotificationChannel channel) => _down.TryGetValue(channel, out var down) && down;

    public void SetDown(NotificationChannel channel, bool down) => _down[channel] = down;
}

/// <summary>
/// Simulated SMS, e-mail or push delivery: it only writes to the log. One instance is registered per channel.
/// </summary>
public sealed class MockNotificationProvider(NotificationChannel channel, MockNotificationSwitches switches, ILogger<MockNotificationProvider> logger) : INotificationProvider
{
    public NotificationChannel Channel => channel;

    public Task<NotificationSendResult> SendAsync(string recipient, string content, CancellationToken cancellationToken)
    {
        if (switches.IsDown(channel))
        {
            logger.LogWarning("{Channel} mock provider is down; message was not delivered.", channel);
            return Task.FromResult(new NotificationSendResult(false, $"{channel} provider unavailable"));
        }

        // Do not log personal contact details or notification bodies, even in development.
        logger.LogInformation("{Channel} mock notification accepted for simulated delivery.", channel);
        return Task.FromResult(new NotificationSendResult(true));
    }
}
