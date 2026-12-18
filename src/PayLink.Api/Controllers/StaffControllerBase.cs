using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace PayLink.Api.Controllers;

/// <summary>Shared role and identity checks for support and administrator routes.</summary>
public abstract class StaffControllerBase : ControllerBase
{
    protected bool TryGetStaff(bool adminOnly, out Guid actorId, out ActionResult? denied)
    {
        actorId = Guid.Empty;
        denied = null;
        if (User.Identity?.IsAuthenticated != true)
        {
            denied = Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Authentication required." });
            return false;
        }

        if (!User.IsInRole("Admin") && (adminOnly || !User.IsInRole("Support")))
        {
            denied = Forbid();
            return false;
        }

        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(subject, out actorId))
        {
            denied = Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Staff identity is invalid." });
            return false;
        }

        return true;
    }

    protected ActionResult Failure(string code, string message)
    {
        var status = code is "biller_not_found" or "settlement_file_missing" or "not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return StatusCode(status, new ProblemDetails { Status = status, Title = message, Extensions = { ["errorCode"] = code } });
    }
}
