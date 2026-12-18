using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Notifications;

namespace PayLink.Api.Controllers;

[Route("api/customer/notifications")]
public sealed class CustomerNotificationsController(INotificationRepository notifications) : CustomerApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var messages = await notifications.ListForCustomerAsync(CurrentCustomerId, cancellationToken);
        var items = messages.GroupBy(x => new { x.PaymentReference, x.EventKind })
            .Select(group =>
            {
                var message = group.OrderBy(x => x.Channel).First();
                return new
                {
                    id = message.Id,
                    title = Title(message.EventKind),
                    desc = message.Content,
                    time = message.CreatedAt,
                    unread = group.Any(x => !x.IsRead),
                    route = "/transactions",
                    reference = message.PaymentReference,
                };
            })
            .OrderByDescending(x => x.time)
            .ToArray();
        return Ok(items);
    }

    [HttpPut("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken cancellationToken)
        => await notifications.MarkReadAsync(CurrentCustomerId, notificationId, cancellationToken) ? NoContent() : NotFound();

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
        => Ok(new { updated = await notifications.MarkAllReadAsync(CurrentCustomerId, cancellationToken) });

    private static string Title(string kind) => kind switch
    {
        "completed" => "Payment completed",
        "failed" => "Payment failed",
        _ => "Payment update",
    };
}
