using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Catalog;

namespace PayLink.Api.Controllers;

/// <summary>Exposes customer catalog reads and administrator biller/service maintenance routes.</summary>
[ApiController]
[Route("api")]
public sealed class BillerCatalogController(IBillerCatalogService catalog) : ControllerBase
{
    /// <summary>Lists active billers and their active services and required fields.</summary>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Customer-visible biller catalog.</returns>
    [HttpGet("billers")]
    [ProducesResponseType(typeof(IReadOnlyList<BillerCatalogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BillerCatalogDto>>> ListActive(CancellationToken cancellationToken)
        => Ok(await catalog.ListActiveAsync(cancellationToken));

    /// <summary>Retrieves one active service and its required inputs.</summary>
    /// <param name="billerCode">Biller code.</param>
    /// <param name="serviceCode">Service code.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The service schema or a not-found/disabled reason.</returns>
    [HttpGet("billers/{billerCode}/services/{serviceCode}")]
    [ProducesResponseType(typeof(BillerServiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BillerServiceDto>> GetService(string billerCode, string serviceCode, CancellationToken cancellationToken)
    {
        var result = await catalog.GetActiveServiceAsync(billerCode, serviceCode, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Adds a biller as an administrator.</summary>
    /// <param name="request">New biller details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created biller or an error.</returns>
    [HttpPost("admin/billers")]
    [ProducesResponseType(typeof(BillerCatalogDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerCatalogDto>> AddBiller([FromBody] AdminAddBillerBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.AddBillerAsync(request.Biller, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? CreatedAtAction(nameof(ListActive), new { }, result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Updates biller configuration as an administrator.</summary>
    /// <param name="code">Stable biller code.</param>
    /// <param name="request">Mutable biller details and audit reason.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The updated biller or an error.</returns>
    [HttpPut("admin/billers/{code}")]
    [ProducesResponseType(typeof(BillerCatalogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerCatalogDto>> UpdateBiller(string code, [FromBody] AdminUpdateBillerBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.UpdateBillerAsync(code, request.Biller, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Disables a biller for new operations as an administrator.</summary>
    /// <param name="code">Biller code.</param>
    /// <param name="request">Reason for disabling.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The disabled biller or an error.</returns>
    [HttpPost("admin/billers/{code}/disable")]
    [ProducesResponseType(typeof(BillerCatalogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerCatalogDto>> DisableBiller(string code, [FromBody] AdminReasonBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.DisableBillerAsync(code, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Adds a biller service and its required inputs as an administrator.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="request">Service details and audit reason.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created service or an error.</returns>
    [HttpPost("admin/billers/{billerCode}/services")]
    [ProducesResponseType(typeof(BillerServiceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerServiceDto>> AddService(string billerCode, [FromBody] AdminAddServiceBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.AddServiceAsync(billerCode, request.Service, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created, result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Updates service details and required inputs as an administrator.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="serviceCode">Stable service code.</param>
    /// <param name="request">Mutable service details and audit reason.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The updated service or an error.</returns>
    [HttpPut("admin/billers/{billerCode}/services/{serviceCode}")]
    [ProducesResponseType(typeof(BillerServiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerServiceDto>> UpdateService(string billerCode, string serviceCode, [FromBody] AdminUpdateServiceBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.UpdateServiceAsync(billerCode, serviceCode, request.Service, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Disables a service for new operations as an administrator.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="serviceCode">Service code.</param>
    /// <param name="request">Reason for disabling.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The disabled service or an error.</returns>
    [HttpPost("admin/billers/{billerCode}/services/{serviceCode}/disable")]
    [ProducesResponseType(typeof(BillerServiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BillerServiceDto>> DisableService(string billerCode, string serviceCode, [FromBody] AdminReasonBody request, CancellationToken cancellationToken)
    {
        if (!TryGetAdministrator(out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await catalog.DisableServiceAsync(billerCode, serviceCode, actorId, request.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ServiceFailure(result.ErrorCode!, result.Error!);
    }

    private bool TryGetAdministrator(out Guid actorId, out ActionResult? denied)
    {
        actorId = Guid.Empty;
        denied = null;
        if (User.Identity?.IsAuthenticated != true)
        {
            denied = Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Authentication required." });
            return false;
        }
        if (!User.IsInRole("Admin"))
        {
            denied = Forbid();
            return false;
        }
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(actor, out actorId))
        {
            denied = Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Administrator identity is invalid." });
            return false;
        }
        return true;
    }

    private ActionResult ServiceFailure(string code, string message)
    {
        var status = code switch
        {
            "biller_not_found" or "service_not_found" => StatusCodes.Status404NotFound,
            "biller_disabled" or "service_disabled" or "biller_code_exists" => StatusCodes.Status409Conflict,
            "audit_unavailable" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest
        };
        return Problem(statusCode: status, title: message, extensions: new Dictionary<string, object?> { ["code"] = code });
    }
}

/// <summary>Request body for adding a biller.</summary>
public sealed record AdminAddBillerBody(AddBillerRequest Biller, string Reason);
/// <summary>Request body for updating a biller.</summary>
public sealed record AdminUpdateBillerBody(UpdateBillerRequest Biller, string Reason);
/// <summary>Request body containing an administrator's reason.</summary>
public sealed record AdminReasonBody(string Reason);
/// <summary>Request body for adding a biller service.</summary>
public sealed record AdminAddServiceBody(AddBillerServiceRequest Service, string Reason);
/// <summary>Request body for updating a biller service.</summary>
public sealed record AdminUpdateServiceBody(UpdateBillerServiceRequest Service, string Reason);
