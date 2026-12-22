using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PayLink.Application.Accounts;
using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;

namespace PayLink.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(
    IAccountService accounts,
    IAccountRepository accountRepository,
    IWalletRepository wallets,
    IPasswordHasher<Customer> passwordHasher,
    IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterBody body, CancellationToken cancellationToken)
    {
        var contactIdentifier = body.ContactIdentifier?.Trim();
        if (string.IsNullOrWhiteSpace(contactIdentifier))
        {
            return BadRequest(new { code = "contact_required", error = "An email address or phone number is required for sign-in." });
        }

        if (string.IsNullOrWhiteSpace(body.Password))
        {
            return BadRequest(new { code = "password_required", error = "Password is required." });
        }

        if (body.EmailAddress is not null && !System.Net.Mail.MailAddress.TryCreate(body.EmailAddress, out _))
        {
            return BadRequest(new { code = "invalid_email", error = "Enter a valid email address." });
        }

        if (body.PhoneNumber is not null && body.PhoneNumber.Count(char.IsDigit) < 7)
        {
            return BadRequest(new { code = "invalid_phone", error = "Enter a valid phone number." });
        }

        if (!string.Equals(contactIdentifier, body.EmailAddress?.Trim(), StringComparison.OrdinalIgnoreCase)
            && !string.Equals(contactIdentifier, body.PhoneNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { code = "invalid_contact", error = "Use the registered email or phone number as the sign-in contact." });
        }

        var result = await accounts.RegisterAsync(
            new RegisterCustomerRequest(contactIdentifier, body.DisplayName, body.Password, body.EmailAddress, body.PhoneNumber), cancellationToken);
        if (!result.Succeeded)
        {
            return result.ErrorCode == "duplicate_customer"
                ? Conflict(new { code = result.ErrorCode, error = result.Error })
                : BadRequest(new { code = result.ErrorCode, error = result.Error });
        }

        var customer = await accountRepository.GetCustomerAsync(result.Value!.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Problem("The new account could not be loaded.");
        }

        await IssueTokenAsync(customer);
        return new EmptyResult();
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginBody body, CancellationToken cancellationToken)
    {
        var customer = await accountRepository.GetByContactAsync(body.Identifier, cancellationToken);
        if (customer?.PasswordHash is null || customer.Status != AccountStatus.Active
            || passwordHasher.VerifyHashedPassword(customer, customer.PasswordHash, body.Password)
                == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { code = "invalid_credentials", error = "The contact or password is incorrect." });
        }

        await IssueTokenAsync(customer);
        return new EmptyResult();
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("admin-login")]
    public async Task<IActionResult> AdminLogin(AdminLoginBody body)
    {
        var configuredEmail = configuration["Staff:AdminEmail"];
        var passwordHash = configuration["Staff:AdminPasswordHash"];
        if (!Guid.TryParse(configuration["Staff:AdminId"], out var adminId)
            || string.IsNullOrWhiteSpace(configuredEmail)
            || string.IsNullOrWhiteSpace(passwordHash)
            || !string.Equals(body.Email?.Trim(), configuredEmail, StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized(new { code = "invalid_credentials", error = "The email or password is incorrect." });
        }

        var admin = new Customer(adminId, configuredEmail, "PayLink Administrator", DateTimeOffset.UtcNow);
        if (passwordHasher.VerifyHashedPassword(admin, passwordHash, body.Password ?? string.Empty)
            == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { code = "invalid_credentials", error = "The email or password is incorrect." });
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, adminId.ToString()),
            new Claim(ClaimTypes.Name, "PayLink Administrator"),
            new Claim(ClaimTypes.Email, configuredEmail),
            new Claim(ClaimTypes.Role, "Admin"),
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, BearerTokenDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(BearerTokenDefaults.AuthenticationScheme, principal);
        return new EmptyResult();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
        {
            return Unauthorized();
        }

        var account = await accounts.GetAsync(customerId, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }

    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordBody body, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
        {
            return Unauthorized();
        }

        var result = await accounts.ChangePasswordAsync(customerId,
            new ChangeCustomerPasswordRequest(body.CurrentPassword, body.NewPassword), cancellationToken);
        if (result.Succeeded)
        {
            return NoContent();
        }

        return result.ErrorCode switch
        {
            "account_not_found" => NotFound(new { code = result.ErrorCode, error = result.Error }),
            "invalid_current_password" => Unauthorized(new { code = result.ErrorCode, error = result.Error }),
            _ => BadRequest(new { code = result.ErrorCode, error = result.Error }),
        };
    }

    private async Task IssueTokenAsync(Customer customer)
    {
        var wallet = await wallets.GetByCustomerAsync(customer.Id, HttpContext.RequestAborted);
        if (wallet is null)
        {
            throw new InvalidOperationException("The customer wallet is missing.");
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString()),
            new Claim(ClaimTypes.Name, customer.DisplayName),
            new Claim(ClaimTypes.Role, "Customer"),
            new Claim("contact", customer.ContactIdentifier),
        };
        if (customer.IsAgent) claims.Add(new Claim(ClaimTypes.Role, "Agent"));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, BearerTokenDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(BearerTokenDefaults.AuthenticationScheme, principal);
    }

    public sealed record RegisterBody(string ContactIdentifier, string DisplayName, string Password,
        string? EmailAddress = null, string? PhoneNumber = null);
    public sealed record LoginBody(string Identifier, string Password);
    public sealed record ChangePasswordBody(string CurrentPassword, string NewPassword);
    public sealed record AdminLoginBody(string? Email, string? Password);
}
