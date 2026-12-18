using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Accounts;
using PayLink.Infrastructure;
using PayLink.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// HTTP serialization and API description.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Customer authentication and endpoint authorization.
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(BearerTokenDefaults.AuthenticationScheme, options =>
        options.BearerTokenExpiration = TimeSpan.FromHours(1));
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<Customer>, PasswordHasher<Customer>>();

// Limit repeated credential attempts per client address.
builder.Services.AddRateLimiter(options => options.AddPolicy("auth", context =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        })));

// Browser origins come from environment-specific configuration. Production must
// name the actual frontend origin instead of inheriting localhost development URLs.
var frontendOrigins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
if (builder.Environment.IsProduction() && frontendOrigins.Length == 0)
{
    throw new InvalidOperationException("Frontend:AllowedOrigins must contain the hosted frontend origin in Production.");
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    if (frontendOrigins.Length == 0)
    {
        policy.SetIsOriginAllowed(_ => false);
        return;
    }

    policy.WithOrigins(frontendOrigins).AllowAnyHeader().AllowAnyMethod();
}));
builder.Services.AddPayLinkInfrastructure(builder.Configuration);

// Persist auth-protection keys when a shared writable path is configured.
var dataProtectionPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionPath))
{
    Directory.CreateDirectory(dataProtectionPath);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));
}

var app = builder.Build();

// Middleware order matters: CORS and rate limiting run before protected actions.
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    // Schema changes stay opt-in; operators can enable this for a reviewed migration deployment.
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
    await db.Database.MigrateAsync();
}

// Keep the API contract reachable in every environment for clients and operators.
app.MapOpenApi();

// Lightweight container/orchestrator health endpoint.
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health/ready", async (PayLinkDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "Ready" })
            : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Database is unavailable.");
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        app.Logger.LogWarning(exception, "Readiness check could not connect to the database.");
        return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Database is unavailable.");
    }
});
app.MapControllers();

app.Run();

public partial class Program;
