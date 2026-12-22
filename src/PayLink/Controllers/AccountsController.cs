using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Accounts;

namespace PayLink.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(IAccountService accounts) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return result.ErrorCode == "duplicate_customer"
                ? Conflict(new { result.ErrorCode, result.Error })
                : BadRequest(new { result.ErrorCode, result.Error });
        }

        return CreatedAtAction(nameof(Get), new { customerId = result.Value!.CustomerId }, result.Value);
    }

    [HttpGet("{customerId:guid}")]
    public async Task<IActionResult> Get(Guid customerId, CancellationToken cancellationToken)
        => await accounts.GetAsync(customerId, cancellationToken) is { } account ? Ok(account) : NotFound();

    [HttpPost("{customerId:guid}/verification/approve")]
    public async Task<IActionResult> ApproveVerification(Guid customerId, VerificationApproval approval, CancellationToken cancellationToken)
    {
        var result = await accounts.ApproveVerificationAsync(customerId, approval, cancellationToken);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }
        return result.ErrorCode == "not_found"
            ? NotFound(new { result.ErrorCode, result.Error })
            : BadRequest(new { result.ErrorCode, result.Error });
    }
}
