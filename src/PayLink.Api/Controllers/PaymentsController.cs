using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Payments;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService payments) : CustomerApiControllerBase
{
    [HttpPost("inquiries")]
    public async Task<IActionResult> Inquire(BillInquiryRequest request, CancellationToken cancellationToken)
    {
        var result = await payments.InquireAsync(request with { CustomerId = CurrentCustomerId }, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result.ErrorCode!, result.Error!);
    }

    [HttpPost]
    public async Task<IActionResult> Execute(ExecutePaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await payments.ExecuteAsync(request with { CustomerId = CurrentCustomerId, AgentId = null }, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result.ErrorCode!, result.Error!);
    }

    [HttpGet("{paymentReference}")]
    public async Task<IActionResult> Get(string paymentReference, CancellationToken cancellationToken)
    {
        var details = await payments.GetByReferenceAsync(paymentReference, cancellationToken);
        if (details is null || details.CustomerId != CurrentCustomerId)
        {
            return NotFound();
        }

        return Ok(new { payment = details.Payment, history = details.History });
    }

    private IActionResult Failure(string code, string message)
    {
        var status = code switch
        {
            "customer_not_found" or "quote_not_found" => StatusCodes.Status404NotFound,
            "insufficient_funds" or "quote_unavailable" or "idempotency_conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return Problem(statusCode: status, title: message,
            extensions: new Dictionary<string, object?> { ["code"] = code });
    }
}
