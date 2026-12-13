using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PayLink.Application.Notifications;

namespace PayLink.Infrastructure.Notifications;

/// <summary>
/// In-process event queue. The payment module publishes into it and returns immediately;
/// <see cref="NotificationDispatcher"/> consumes it in the background. A real broker (RabbitMQ, Service Bus) can replace this class later.
/// </summary>
public sealed class PaymentEventBus : IPaymentEventPublisher
{
    private readonly Channel<PaymentOutcomeEvent> _queue = Channel.CreateUnbounded<PaymentOutcomeEvent>(
        new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<PaymentOutcomeEvent> Reader => _queue.Reader;

    public void Publish(PaymentOutcomeEvent paymentEvent) => _queue.Writer.TryWrite(paymentEvent);
}

/// <summary>Consumes payment events and asks the notification service to send the messages. Any failure is logged and the next event continues.</summary>
public sealed class NotificationDispatcher(PaymentEventBus bus, IServiceScopeFactory scopes, ILogger<NotificationDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var paymentEvent in bus.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
                    await notifications.NotifyPaymentOutcomeAsync(paymentEvent, stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Notification for payment {Reference} ({Kind}) could not be processed.", paymentEvent.PaymentReference, paymentEvent.Kind);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }
}
