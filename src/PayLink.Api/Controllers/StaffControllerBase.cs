using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace PayLink.Api.Controllers;

/// <summary>
/// Shared check for support and administrator routes, using the same claims the catalog admin routes use.
/// Authentication is not wired in Program.cs yet, so for local demos set Staff:AllowAnonymousInDevelopment=true
/// (it only works when ASPNETCORE_ENVIRONMENT is Development).
/// </summary>
public abstract class StaffControllerBase(IWebHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    protected bool TryGetStaff(bool adminOnly, out Guid actorId, out ActionResult? denied)
    {
        actorId = Guid.Empty;
        denied = null;
        if (environment.IsDevelopment() && configuration.GetValue("Staff:AllowAnonymousInDevelopment", false))
        {
            actorId = Guid.Parse("00000000-0000-0000-0000-00000000d3a0");
            return true;
        }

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
