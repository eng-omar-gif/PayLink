using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Accounts;
using PayLink.Application.Payments;
using PayLink.Application.Catalog;
using PayLink.Application.Fees;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Reconciliation;
using PayLink.Domain.Accounts;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/admin")]
public sealed class AdminOperationsController(
    IAccountService accounts,
    IPaymentRepository paymentRepository,
    IPaymentService paymentService,
    IRefundService refunds,
    IAdminBusinessRuleService businessRules,
    IReconciliationService reconciliation,
    IBillerCatalogAuditSink audit) : StaffControllerBase
{
    [HttpGet("payments")]
    public async Task<ActionResult> Payments([FromQuery] int take = 100, CancellationToken cancellationToken = default)
    {
        if (!TryGetStaff(true, out _, out var denied))
        {
            return denied!;
        }

        return Ok(await paymentRepository.ListRecentForAdminAsync(take, cancellationToken));
    }

    [HttpPost("payments/{paymentReference}/approve")]
    public async Task<ActionResult> ApprovePayment(string paymentReference, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await paymentService.ApprovePaymentAsync(paymentReference, actorId, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "PaymentApproved", paymentReference, "Admin approved bill request", result.Value!.Status.ToString(), DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    [HttpPost("payments/{paymentReference}/reject")]
    public async Task<ActionResult> RejectPayment(string paymentReference, [FromBody] RejectPaymentBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied))
        {
            return denied!;
        }

        if (body is null || string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 300)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A refusal reason of at most 300 characters is required." });
        }

        var result = await paymentService.RejectPaymentAsync(paymentReference, actorId, body.Reason.Trim(), cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "PaymentRejected", paymentReference, body.Reason, result.Value!.Status.ToString(), DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    [HttpGet("verification-review")]
    public async Task<ActionResult> VerificationReview(CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied))
        {
            return denied!;
        }

        return Ok(await accounts.ListBasicCustomersAsync(cancellationToken));
    }

    [HttpPost("customers/{customerId:guid}/verify")]
    public async Task<ActionResult> VerifyCustomer(Guid customerId, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await accounts.ApproveVerificationAsync(customerId, new(actorId), cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "CustomerVerified", customerId.ToString(), "Administrator approved customer verification", result.Value!.VerificationLevel.ToString(), DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value) : result.ErrorCode == "not_found"
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Error })
            : BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Error });
    }

    [HttpPost("customers/{customerId:guid}/block")]
    public Task<ActionResult> BlockCustomer(Guid customerId, [FromBody] AccountStatusReason body, CancellationToken cancellationToken)
        => SetCustomerStatus(customerId, AccountStatus.Disabled, body, cancellationToken);

    [HttpPost("customers/{customerId:guid}/unblock")]
    public Task<ActionResult> UnblockCustomer(Guid customerId, [FromBody] AccountStatusReason body, CancellationToken cancellationToken)
        => SetCustomerStatus(customerId, AccountStatus.Active, body, cancellationToken);

    private async Task<ActionResult> SetCustomerStatus(Guid customerId, AccountStatus status, AccountStatusReason body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out var actorId, out var denied))
        {
            return denied!;
        }

        if (body is null || string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 300)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A reason of at most 300 characters is required." });
        }

        var result = await accounts.SetStatusAsync(customerId, status, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, status == AccountStatus.Disabled ? "CustomerBlocked" : "CustomerUnblocked",
                customerId.ToString(), body.Reason.Trim(), status.ToString(), DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? NoContent() : result.ErrorCode == "not_found"
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Error })
            : BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Error });
    }

    public sealed record AccountStatusReason(string Reason);

    [HttpPost("customers/{customerId:guid}/agent")]
    public async Task<ActionResult> SetAgent(Guid customerId, [FromBody] SetAgentBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        if (body is null || string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 300)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A reason of at most 300 characters is required." });
        }

        var result = await accounts.SetAgentStatusAsync(customerId, body.IsAgent, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, body.IsAgent ? "AgentEnabled" : "AgentDisabled", customerId.ToString(),
                body.Reason.Trim(), $"IsAgent: {body.IsAgent}", DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? NoContent() : Failure(result.ErrorCode!, result.Error!);
    }

    public sealed record SetAgentBody(bool IsAgent, string Reason);

    [HttpPut("business-rules/fees/{serviceCode}")]
    public async Task<ActionResult> UpdateFeeRule(string serviceCode, [FromBody] FeeRuleUpdateBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        if (body is null) return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Fee rule details are required." });
        var request = new FeeRuleUpdate(serviceCode, body.Type, body.FixedAmount, body.PercentageRate,
            body.MinimumFee, body.Tiers ?? [], body.Reason);
        var result = await businessRules.UpdateFeeRuleAsync(actorId, request, cancellationToken);
        return result.Succeeded ? NoContent() : Failure(result.ErrorCode!, result.Error!);
    }

    [HttpPut("business-rules/daily-limits/{verificationLevel}")]
    public async Task<ActionResult> UpdateDailyLimit(string verificationLevel, [FromBody] DailyLimitUpdateBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied)) return denied!;
        if (body is null) return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Daily limit details are required." });
        var result = await businessRules.UpdateDailyLimitAsync(actorId,
            new DailyLimitUpdate(verificationLevel, body.Amount, body.Reason), cancellationToken);
        return result.Succeeded ? NoContent() : Failure(result.ErrorCode!, result.Error!);
    }

    public sealed record FeeRuleUpdateBody(PayLink.Domain.Fees.FeeRuleType Type, decimal FixedAmount,
        decimal PercentageRate, decimal MinimumFee, PayLink.Domain.Fees.FeeTier[]? Tiers, string Reason);
    public sealed record DailyLimitUpdateBody(decimal Amount, string Reason);

    [HttpGet("daily-totals")]
    public async Task<ActionResult> DailyTotals([FromQuery] DateOnly? date, [FromServices] TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied)) return denied!;
        var day = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), CairoZone()).DateTime);
        var fromLocal = DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var toLocal = fromLocal.AddDays(1);
        var from = new DateTimeOffset(fromLocal, CairoZone().GetUtcOffset(fromLocal));
        var to = new DateTimeOffset(toLocal, CairoZone().GetUtcOffset(toLocal));
        return Ok(new { date = day, billers = await paymentRepository.GetDailyTotalsAsync(from, to, cancellationToken) });
    }

    private static TimeZoneInfo CairoZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); }
    }

    [HttpGet("refunds")]
    public async Task<ActionResult> PendingRefunds(CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out _, out var denied)) return denied!;
        return Ok(await refunds.ListPendingAsync(cancellationToken));
    }

    [HttpPost("refunds/{refundId:guid}/approve")]
    public async Task<ActionResult> ApproveRefund(Guid refundId, [FromBody] ApproveRefundBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out var actorId, out var denied)) return denied!;
        if (body is null || string.IsNullOrWhiteSpace(body.BillerReversalReference))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A confirmed biller reversal reference is required." });
        }

        var result = await refunds.ApproveAsync(refundId, actorId, body.BillerReversalReference, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "RefundApproved", result.Value!.PaymentReference,
                "Support approved after biller reversal confirmation", body.BillerReversalReference, DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    [HttpPost("refunds/{refundId:guid}/reject")]
    public async Task<ActionResult> RejectRefund(Guid refundId, [FromBody] RejectPaymentBody body, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(false, out var actorId, out var denied)) return denied!;
        if (body is null || string.IsNullOrWhiteSpace(body.Reason))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A refusal reason is required." });
        }

        var result = await refunds.RejectAsync(refundId, actorId, body.Reason, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "RefundRejected", result.Value!.PaymentReference,
                body.Reason, "Refund declined", DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value) : DecisionFailure(result.ErrorCode!, result.Error!);
    }

    public sealed record ApproveRefundBody(string BillerReversalReference);

    [HttpGet("reconciliation/differences")]
    public async Task<ActionResult> Differences([FromQuery] ReviewStatus? status, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out _, out var denied))
        {
            return denied!;
        }

        return Ok(await reconciliation.ListDifferencesAsync(status, cancellationToken));
    }

    [HttpPost("reconciliation/differences/{differenceId:guid}/review")]
    public async Task<ActionResult> ReviewDifference(Guid differenceId, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied))
        {
            return denied!;
        }

        var result = await reconciliation.MarkReviewedAsync(differenceId, actorId, cancellationToken);
        if (result.Succeeded)
        {
            await audit.RecordAdminActionAsync(actorId, "ReconciliationDifferenceReviewed", differenceId.ToString(),
                "Support reviewed reconciliation difference", result.Value!.PaymentReference, DateTimeOffset.UtcNow, cancellationToken);
        }
        return result.Succeeded ? Ok(result.Value)
            : NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Error });
    }

    [HttpPost("reconciliation/run")]
    public async Task<ActionResult> RunReconciliation([FromQuery] DateOnly? date, [FromServices] TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (!TryGetStaff(true, out var actorId, out var denied))
        {
            return denied!;
        }

        var day = date ?? ReconciliationService.CairoDate(timeProvider.GetUtcNow()).AddDays(-1);
        var results = await reconciliation.RunDailyAsync(day, cancellationToken);
        await audit.RecordAdminActionAsync(actorId, "DailyReconciliationRun", day.ToString("yyyy-MM-dd"),
            "Administrator triggered daily reconciliation", $"Biller runs: {results.Count}", timeProvider.GetUtcNow(), cancellationToken);
        return Ok(new { date = day, results });
    }

    private ActionResult DecisionFailure(string code, string message)
    {
        var status = code switch
        {
            "payment_not_found" => StatusCodes.Status404NotFound,
            "payment_not_awaiting_approval" or "payment_decision_conflict" or "refund_already_approved" or "refund_already_rejected" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return StatusCode(status, new ProblemDetails { Status = status, Title = message, Extensions = { ["errorCode"] = code } });
    }

    public sealed record RejectPaymentBody(string Reason);
}
