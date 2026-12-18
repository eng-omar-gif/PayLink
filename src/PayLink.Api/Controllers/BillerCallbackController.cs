using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Integrations;

namespace PayLink.Api.Controllers;

/// <summary>Accepts TopUpNet's final callback and delegates payment transitions to Payment Processing.</summary>
[ApiController]
[Route("api/biller-callbacks")]
public sealed class BillerCallbackController(ITopUpNetCallbackService callbacks, IWebHostEnvironment environment) : ControllerBase
{
    /// <summary>Receives one final TopUpNet success or failed callback.</summary>
    /// <param name="callback">Payment reference, final status, and optional refusal code.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Applied, duplicate, unmatched, rejected, or unavailable receipt status.</returns>
    [HttpPost("topupnet")]
    [ProducesResponseType(typeof(TopUpNetCallbackResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TopUpNetCallbackResult>> ReceiveTopUpNet([FromBody] TopUpNetCallback callback, CancellationToken cancellationToken)
    {
        // No provider signing/replay contract is configured yet. Never accept unauthenticated
        // financial callbacks outside local development until that contract is implemented.
        if (!environment.IsDevelopment()) return NotFound();

        var result = await callbacks.HandleAsync(callback, cancellationToken);
        return result.Disposition switch
        {
            TopUpNetCallbackDisposition.Applied or TopUpNetCallbackDisposition.DuplicateIgnored => Ok(result),
            TopUpNetCallbackDisposition.Unmatched => NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Message }),
            TopUpNetCallbackDisposition.Rejected => BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Message }),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Title = result.Message })
        };
    }
}
