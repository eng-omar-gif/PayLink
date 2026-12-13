using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Notifications;
using PayLink.Domain.Notifications;
using PayLink.Infrastructure.Notifications;

namespace PayLink.Api.Controllers;

/// <summary>Support can see what was sent for a payment. Administrators can switch a mock channel off to demonstrate retries.</summary>
[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(INotificationService notifications, MockNotificationSwitches switches,
    IWebHostEnvironment environment, IConfiguration configuration) : StaffControllerBase(environment, configuration)
{
    [HttpGet("payments/{paymentReference}")]
    public async Task<ActionResult> ForPayment(string paymentReference, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied)) return denied!;
        return Ok(await notifications.ListForPaymentAsync(paymentReference, cancellationToken));
    }

    /// <summary>Makes the mock SMS, e-mail or push provider fail (down=true) or work again (down=false).</summary>
    [HttpPost("simulate/{channel}/{down:bool}")]
    public ActionResult Simulate(NotificationChannel channel, bool down)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        switches.SetDown(channel, down);
        return Ok(new { channel = channel.ToString(), down });
    }
}
