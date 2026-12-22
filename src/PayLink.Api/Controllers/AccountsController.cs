using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Accounts;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(IAccountService accounts) : CustomerApiControllerBase
{
    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileBody body, CancellationToken cancellationToken)
    {
        var result = await accounts.UpdateProfileAsync(CurrentCustomerId, new(body.DisplayName, body.EmailAddress, body.PhoneNumber), cancellationToken);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        if (result.ErrorCode == "not_found")
        {
            return NotFound();
        }

        return BadRequest(new { code = result.ErrorCode, error = result.Error });
    }

    [HttpGet("{customerId:guid}")]
    public async Task<IActionResult> Get(Guid customerId, CancellationToken cancellationToken)
    {
        if (RequireOwnCustomer(customerId) is { } blocked)
        {
            return blocked;
        }

        var account = await accounts.GetAsync(customerId, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }
    public sealed record UpdateProfileBody(string DisplayName, string? EmailAddress, string? PhoneNumber);
}
