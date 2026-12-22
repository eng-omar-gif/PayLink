using System.Text;
using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Reconciliation;

namespace PayLink.Api.Controllers;

/// <summary>Support and administrator routes to trigger reconciliation and read its report.</summary>
[ApiController]
[Route("api/reconciliation")]
public sealed class ReconciliationController(IReconciliationService reconciliation, TimeProvider timeProvider) : StaffControllerBase
{
    /// <summary>Runs the daily reconciliation now for every active biller (default: yesterday, Cairo time). Files are read from the settlement folder.</summary>
    [HttpPost("run")]
    [ProducesResponseType(typeof(IReadOnlyList<ReconciliationRunItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult> Run([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied))
        {
            return denied!;
        }

        var day = date ?? ReconciliationService.CairoDate(timeProvider.GetUtcNow()).AddDays(-1);
        return Ok(new { date = day, results = await reconciliation.RunDailyAsync(day, cancellationToken) });
    }

    /// <summary>Reconciles one biller's settlement file sent as CSV text in the request body.</summary>
    [HttpPost("{billerCode}")]
    [Consumes("text/plain", "text/csv")]
    public async Task<ActionResult> Upload(string billerCode, [FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied))
        {
            return denied!;
        }

        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var result = await reconciliation.ReconcileTextAsync(billerCode, date, await reader.ReadToEndAsync(cancellationToken), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result.ErrorCode!, result.Error!);
    }

    /// <summary>Reconciles one biller's file {BILLERCODE}-{yyyy-MM-dd}.csv from the settlement folder.</summary>
    [HttpPost("{billerCode}/from-file")]
    public async Task<ActionResult> FromFile(string billerCode, [FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied))
        {
            return denied!;
        }

        var result = await reconciliation.ReconcileFromFileAsync(billerCode, date, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result.ErrorCode!, result.Error!);
    }

    /// <summary>The report: all differences, or only Open / Reviewed ones.</summary>
    [HttpGet("differences")]
    public async Task<ActionResult> ListDifferences([FromQuery] ReviewStatus? status, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied))
        {
            return denied!;
        }

        return Ok(await reconciliation.ListDifferencesAsync(status, cancellationToken));
    }

    /// <summary>Support marks a difference as reviewed.</summary>
    [HttpPost("differences/{differenceId:guid}/review")]
    public async Task<ActionResult> Review(Guid differenceId, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await reconciliation.MarkReviewedAsync(differenceId, actorId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result.ErrorCode!, result.Error!);
    }
}
