using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PayLink.Application.Integrations;

namespace PayLink.Api.Controllers;

/// <summary>Accepts TopUpNet's final callback and delegates payment transitions to Payment Processing.</summary>
[ApiController]
[Route("api/biller-callbacks")]
public sealed class BillerCallbackController(ITopUpNetCallbackService callbacks, IConfiguration configuration, TimeProvider timeProvider) : ControllerBase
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
        var secret = configuration["BillerIntegrations:TopUpNet:CallbackSigningSecret"];
        var timestampText = Request.Headers["X-TopUpNet-Timestamp"].ToString();
        var signatureText = Request.Headers["X-TopUpNet-Signature"].ToString();
        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (string.IsNullOrWhiteSpace(secret)
            || !long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)
            || timestamp < now - 300 || timestamp > now + 300
            || !IsValidSignature(secret, timestampText, signatureText, callback))
        {
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "TopUpNet callback authentication failed." });
        }

        var result = await callbacks.HandleAsync(callback, cancellationToken);
        return result.Disposition switch
        {
            TopUpNetCallbackDisposition.Applied or TopUpNetCallbackDisposition.DuplicateIgnored => Ok(result),
            TopUpNetCallbackDisposition.Unmatched => NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Message }),
            TopUpNetCallbackDisposition.Rejected => BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Message }),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Title = result.Message })
        };
    }

    private static bool IsValidSignature(string secret, string timestamp, string signature, TopUpNetCallback callback)
    {
        if (string.IsNullOrWhiteSpace(signature)
            || string.IsNullOrWhiteSpace(callback.PaymentReference)
            || string.IsNullOrWhiteSpace(callback.Status))
        {
            return false;
        }

        try
        {
            var canonical = string.Join('|', callback.PaymentReference.Trim(), callback.Status.Trim().ToLowerInvariant(), callback.ReasonCode ?? string.Empty, timestamp);
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(canonical));
            var supplied = Convert.FromHexString(signature);
            return supplied.Length == expected.Length && CryptographicOperations.FixedTimeEquals(supplied, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
