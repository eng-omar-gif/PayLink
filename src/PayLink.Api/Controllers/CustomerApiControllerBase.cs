using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace PayLink.Api.Controllers;

/// <summary>Customer routes require a bearer identity and may only access that identity's records.</summary>
[Authorize]
public abstract class CustomerApiControllerBase : ControllerBase
{
    protected Guid CurrentCustomerId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : Guid.Empty;

    protected ActionResult? RequireOwnCustomer(Guid requestedId) => requestedId == CurrentCustomerId
        ? null : NotFound();
}
