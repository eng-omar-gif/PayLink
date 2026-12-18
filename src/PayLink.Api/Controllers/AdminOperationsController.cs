using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Accounts;
using PayLink.Application.Payments;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Reconciliation;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/admin")]
public sealed class AdminOperationsController(
    IAccountService accounts,
    IPaymentRepository paymentRepository,
    IPaymentService paymentService,
    IReconciliationService reconciliation) : StaffControllerBase
{
    [HttpGet("payments")]
    public async Task<ActionResult> Payments([FromQuery] int take = 100, CancellationToken cancellationToken = default)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        return Ok(await paymentRepository.ListRecentForAdminAsync(take, cancellationToken));
    }

    [HttpPost("payments/{paymentReference}/approve")]
    public async Task<ActionResult> ApprovePayment(string paymentReference, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        var result = await paymentService.ApprovePaymentAsync(paymentReference, actorId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    [HttpPost("payments/{paymentReference}/reject")]
    public async Task<ActionResult> RejectPayment(string paymentReference, [FromBody] RejectPaymentBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        var result = await paymentService.RejectPaymentAsync(paymentReference, actorId, body.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    [HttpGet("verification-review")]
    public async Task<ActionResult> VerificationReview(CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        return Ok(await accounts.ListBasicCustomersAsync(cancellationToken));
    }

    [HttpPost("customers/{customerId:guid}/verify")]
    public async Task<ActionResult> VerifyCustomer(Guid customerId, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        var result = await accounts.ApproveVerificationAsync(customerId, new(actorId), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : result.ErrorCode == "not_found"
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Error })
            : BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Error });
    }

    [HttpGet("reconciliation/differences")]
    public async Task<ActionResult> Differences([FromQuery] ReviewStatus? status, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        return Ok(await reconciliation.ListDifferencesAsync(status, cancellationToken));
    }

    [HttpPost("reconciliation/differences/{differenceId:guid}/review")]
    public async Task<ActionResult> ReviewDifference(Guid differenceId, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        var result = await reconciliation.MarkReviewedAsync(differenceId, actorId, cancellationToken);
        return result.Succeeded ? Ok(result.Value)
            : NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Error });
    }

    [HttpPost("reconciliation/run")]
    public async Task<ActionResult> RunReconciliation([FromQuery] DateOnly? date, [FromServices] TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        var day = date ?? ReconciliationService.CairoDate(timeProvider.GetUtcNow()).AddDays(-1);
        return Ok(new { date = day, results = await reconciliation.RunDailyAsync(day, cancellationToken) });
    }

    private ActionResult DecisionFailure(string code, string message)
    {
        var status = code switch
        {
            "payment_not_found" => StatusCodes.Status404NotFound,
            "payment_not_awaiting_approval" or "payment_decision_conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return StatusCode(status, new ProblemDetails { Status = status, Title = message, Extensions = { ["errorCode"] = code } });
    }

    public sealed record RejectPaymentBody(string Reason);
}
