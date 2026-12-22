using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Payments;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/refunds")]
public sealed class RefundsController(IRefundService refunds) : CustomerApiControllerBase
{
    [HttpPost("{paymentReference}")]
    public async Task<IActionResult> RequestRefund(string paymentReference, CancellationToken cancellationToken)
    {
        var result = await refunds.RequestAsync(CurrentCustomerId, paymentReference, cancellationToken);
        if (result.Succeeded) return StatusCode(StatusCodes.Status201Created, result.Value);
        var status = result.ErrorCode == "payment_not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return Problem(statusCode: status, title: result.Error,
            extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }
}
