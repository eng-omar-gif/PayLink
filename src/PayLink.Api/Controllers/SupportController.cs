using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Support;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/support/tickets")]
public sealed class SupportController(ISupportService support) : CustomerApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateTicketBody body, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await support.CreateAsync(CurrentCustomerId,
                new CreateSupportTicketRequest(body.Category, body.Subject, body.Message), cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ticket);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await support.ListAsync(CurrentCustomerId, cancellationToken));

    public sealed record CreateTicketBody(string Category, string Subject, string Message);
}
