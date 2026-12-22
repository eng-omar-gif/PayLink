using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Wallet;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/wallets/{customerId:guid}")]
public sealed class WalletController(IWalletService wallets, IConfiguration configuration) : CustomerApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid customerId, CancellationToken cancellationToken)
    {
        if (RequireOwnCustomer(customerId) is { } blocked)
        {
            return blocked;
        }

        var balance = await wallets.GetWalletBalanceAsync(customerId, cancellationToken);
        return balance is null ? NotFound() : Ok(balance);
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> History(Guid customerId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        if (RequireOwnCustomer(customerId) is { } blocked)
        {
            return blocked;
        }

        try
        {
            var history = await wallets.GetTransactionHistoryAsync(customerId, page, pageSize, cancellationToken);
            return history is null ? NotFound() : Ok(history);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpPost("funding/card")]
    public async Task<IActionResult> Fund(Guid customerId, FundingBody body, CancellationToken cancellationToken)
    {
        if (RequireOwnCustomer(customerId) is { } blocked)
        {
            return blocked;
        }

        if (!configuration.GetValue<bool>("WalletFunding:AllowSimulatedFunding"))
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Wallet top-up is unavailable until a payment provider is configured.");
        }

        var result = await wallets.FundSimulatedCardAsync(
            new(customerId, body.Amount, body.Reference, CurrentCustomerId, body.Confirmed), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("transfers")]
    public async Task<IActionResult> Transfer(Guid customerId, TransferBody body, CancellationToken cancellationToken)
    {
        if (RequireOwnCustomer(customerId) is { } blocked)
        {
            return blocked;
        }

        var result = await wallets.SendTransferAsync(new(customerId, body.RecipientContactIdentifier,
            body.Amount, body.Reference, CurrentCustomerId, body.Note), cancellationToken);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        var status = result.ErrorCode switch
        {
            "recipient_not_found" or "wallet_not_found" => StatusCodes.Status404NotFound,
            "insufficient_funds" or "reference_conflict" or "concurrent_wallet_update" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return Problem(statusCode: status, title: result.Error,
            extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpPost("agent-consents")]
    public async Task<IActionResult> GrantAgentConsent(Guid customerId, AgentConsentBody body, CancellationToken cancellationToken)
    {
        if (RequireOwnCustomer(customerId) is { } blocked) return blocked;
        var result = await wallets.GrantAgentPaymentConsentAsync(customerId, body.AgentCustomerId, body.ConsentReference, cancellationToken);
        return result.Succeeded ? NoContent() : BadRequest(new { code = result.ErrorCode, error = result.Error });
    }

    public sealed record FundingBody(decimal Amount, string Reference, bool Confirmed = true);
    public sealed record TransferBody(string RecipientContactIdentifier, decimal Amount, string Reference, string? Note = null);
    public sealed record AgentConsentBody(Guid AgentCustomerId, string ConsentReference);
}
