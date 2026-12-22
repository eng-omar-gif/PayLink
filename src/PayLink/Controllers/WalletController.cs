using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Wallet;

namespace PayLink.Controllers;

/// <summary>Wallet endpoints. Bind customer IDs to authenticated claims before production use.</summary>
[ApiController]
[Route("api/wallets/{customerId:guid}")]
public sealed class WalletController(IWalletService wallets) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetBalance(Guid customerId, CancellationToken cancellationToken)
        => await wallets.GetWalletBalanceAsync(customerId, cancellationToken) is { } balance
            ? Ok(balance)
            : NotFound();

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable(Guid customerId, CancellationToken cancellationToken)
        => await wallets.GetAvailableBalanceAsync(customerId, cancellationToken) is { } amount
            ? Ok(new { amount, currency = "EGP" })
            : NotFound();

    [HttpGet("held")]
    public async Task<IActionResult> GetHeld(Guid customerId, CancellationToken cancellationToken)
        => await wallets.GetHeldBalanceAsync(customerId, cancellationToken) is { } amount
            ? Ok(new { amount, currency = "EGP" })
            : NotFound();

    [HttpGet("transactions")]
    public async Task<IActionResult> History(Guid customerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        try
        {
            return await wallets.GetTransactionHistoryAsync(customerId, page, pageSize, cancellationToken) is { } history
                ? Ok(history)
                : NotFound();
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("funding/card")]
    public async Task<IActionResult> SimulatedCardFunding(Guid customerId, SimulatedCardFundingBody body, CancellationToken cancellationToken)
    {
        var result = await wallets.FundSimulatedCardAsync(
            new(customerId, body.Amount, body.Reference, body.ActorId, body.Confirmed),
            cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : result.ErrorCode == "wallet_not_found"
                ? NotFound(new { result.ErrorCode, result.Error })
                : BadRequest(new { result.ErrorCode, result.Error });
    }

    [HttpPost("funding/agent-cash")]
    public async Task<IActionResult> AgentCashFunding(Guid customerId, AgentCashFundingBody body, CancellationToken cancellationToken)
    {
        var result = await wallets.FundAgentCashAsync(
            new(customerId, body.AgentId, body.Amount, body.Reference, body.ConsentReference),
            cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : result.ErrorCode == "wallet_not_found"
                ? NotFound(new { result.ErrorCode, result.Error })
                : StatusCode(
                    result.ErrorCode == "unauthorized_agent" ? 403 : 400,
                    new { result.ErrorCode, result.Error });
    }

    public sealed record SimulatedCardFundingBody(decimal Amount, string Reference, Guid ActorId, bool Confirmed = true);
    public sealed record AgentCashFundingBody(Guid AgentId, decimal Amount, string Reference, string ConsentReference);
}
