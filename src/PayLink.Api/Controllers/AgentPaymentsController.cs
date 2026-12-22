using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Integrations;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;

namespace PayLink.Api.Controllers;

[ApiController]
[Authorize(Roles = "Agent")]
[Route("api/agent/payments")]
public sealed class AgentPaymentsController(IPaymentService payments, IAgentFundingAuthorizer consents) : CustomerApiControllerBase
{
    [HttpPost("inquiries")]
    public async Task<IActionResult> Inquire(AgentInquiryBody body, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(body.CustomerId, body.ConsentReference, cancellationToken)) return Forbid();
        var result = await payments.InquireAsync(new(body.CustomerId, body.BillerCode, body.ServiceCode,
            body.CustomerInputs, body.CustomerAmount), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error);
    }

    [HttpPost]
    public async Task<IActionResult> Execute(AgentPaymentBody body, CancellationToken cancellationToken)
    {
        var agentId = CurrentCustomerId;
        if (!await consents.IsAuthorizedAsync(agentId, body.CustomerId, body.ConsentReference, cancellationToken)) return Forbid();
        var result = await payments.ExecuteAsync(new(body.CustomerId, body.QuoteId, body.IdempotencyKey, agentId, body.ConsentReference), cancellationToken);
        return result.Succeeded ? Ok(result.Value)
            : Problem(statusCode: result.ErrorCode == "agent_consent_required" ? StatusCodes.Status403Forbidden : StatusCodes.Status400BadRequest,
                title: result.Error, extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    private Task<bool> IsAuthorizedAsync(Guid customerId, string consentReference, CancellationToken cancellationToken)
        => consents.IsAuthorizedAsync(CurrentCustomerId, customerId, consentReference, cancellationToken);

    public sealed record AgentInquiryBody(Guid CustomerId, string BillerCode, string ServiceCode,
        IReadOnlyDictionary<string, string?> CustomerInputs, string ConsentReference, decimal? CustomerAmount = null);
    public sealed record AgentPaymentBody(Guid CustomerId, Guid QuoteId, string IdempotencyKey, string ConsentReference);
}
