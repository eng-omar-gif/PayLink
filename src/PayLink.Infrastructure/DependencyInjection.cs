using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Infrastructure.Persistence;

namespace PayLink.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPayLinkInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
        services.AddDbContext<PayLinkDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<WalletRepository>();
        services.AddScoped<IAccountRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IWalletRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<ILedgerRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IFundHoldRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IAgentFundingAuthorizer>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IWalletUnitOfWork>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IWalletService, WalletService>();
        services.AddSingleton<IDailyPaymentLimitPolicy, ConfigurationDailyPaymentLimitPolicy>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}

internal sealed class ConfigurationDailyPaymentLimitPolicy(IConfiguration configuration) : IDailyPaymentLimitPolicy
{
    public decimal GetLimit(PayLink.Domain.Accounts.VerificationLevel level)
    {
        var key = level == PayLink.Domain.Accounts.VerificationLevel.Verified ? "Verified" : "Basic";
        var amount = configuration.GetValue<decimal?>($"BusinessRules:DailyPaymentLimits:{key}");
        return amount is > 0m ? amount.Value : throw new InvalidOperationException($"BusinessRules:DailyPaymentLimits:{key} must be configured as a positive EGP amount.");
    }
}
