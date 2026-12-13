using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Catalog;
using PayLink.Application.Integrations;
using PayLink.Application.Fees;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Infrastructure.Persistence;
using PayLink.Infrastructure.Integrations;
using PayLink.Infrastructure.Configuration;
using PayLink.Domain.Fees;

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
        services.AddScoped<IBillerCatalogRepository, BillerCatalogRepository>();
        services.AddScoped<IBillerCatalogService, BillerCatalogService>();
        services.AddScoped<IBillerCallbackInboxRepository, BillerCallbackInboxRepository>();
        services.AddScoped<ITopUpNetCallbackService, TopUpNetCallbackService>();
        services.AddSingleton<IFeeRuleProvider, ConfigurationFeeRuleProvider>();
        services.AddSingleton(new CommissionRule(configuration.GetValue("BusinessRules:CommissionRate", 0.40m)));
        services.AddScoped<IFeeService, FeeService>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<PaymentService>();
        services.AddScoped<IPaymentService>(sp => sp.GetRequiredService<PaymentService>());
        services.AddScoped<ITopUpNetPaymentOutcomeHandler>(sp => sp.GetRequiredService<PaymentService>());
        var risk = configuration.GetSection("BusinessRules");
        services.AddSingleton(new FraudRuleSettings(
            risk.GetValue("MinimumPayment", 5m), risk.GetValue("MaximumPayment", 10000m),
            risk.GetValue("Velocity:MaximumAttempts", 5), risk.GetValue("Velocity:WindowSeconds", 60),
            risk.GetValue("Velocity:BlockMinutes", 10), risk.GetValue("DailyPaymentLimits:Basic", 5000m),
            risk.GetValue("DailyPaymentLimits:Verified", 30000m)));
        services.AddScoped<IFraudCheckService, FraudCheckService>();
        services.AddSingleton(new PaymentProcessingSettings(TimeSpan.FromSeconds(configuration.GetValue("BusinessRules:BillerTimeoutSeconds", 10))));
        services.AddSingleton<IDailyPaymentLimitPolicy, ConfigurationDailyPaymentLimitPolicy>();
        services.AddSingleton(TimeProvider.System);
        services.AddBillerIntegrations(configuration);
        services.AddNotificationsAndReconciliation(configuration);
        return services;
    }

    private static IServiceCollection AddBillerIntegrations(this IServiceCollection services, IConfiguration configuration)
    {
        var electro = configuration.GetSection("BillerIntegrations:ElectroCo");
        services.AddSingleton(new ElectroCoOptions(
            electro["PaymentEndpoint"] ?? string.Empty,
            TimeSpan.FromSeconds(electro.GetValue("TimeoutSeconds", 10)),
            electro["SigningSecret"] ?? string.Empty,
            electro["MeterFieldName"] ?? "meter_id",
            electro["AmountFieldName"] ?? "amount_in_piasters",
            electro["ReferenceFieldName"] ?? "payment_reference",
            electro["SignatureFieldName"] ?? "signature")
        {
            InquiryEndpoint = electro["InquiryEndpoint"],
            StatusEndpoint = electro["StatusEndpoint"],
            SignatureHeaderName = electro["SignatureHeaderName"] ?? "X-ElectroCo-Signature"
        });
        var aqua = configuration.GetSection("BillerIntegrations:AquaCo");
        services.AddSingleton(new AquaCoOptions(aqua["PaymentEndpoint"] ?? string.Empty, TimeSpan.FromSeconds(aqua.GetValue("TimeoutSeconds", 10)))
        {
            InquiryEndpoint = aqua["InquiryEndpoint"],
            StatusEndpoint = aqua["StatusEndpoint"]
        });
        var topUp = configuration.GetSection("BillerIntegrations:TopUpNet");
        services.AddSingleton(new TopUpNetOptions(topUp["PaymentEndpoint"] ?? string.Empty, topUp["CallbackUrl"] ?? string.Empty,
            TimeSpan.FromSeconds(topUp.GetValue("TimeoutSeconds", 10)))
        { StatusEndpoint = topUp["StatusEndpoint"] });

        var useMockSimulator = configuration.GetValue("BillerIntegrations:UseMockSimulator", false);
        if (useMockSimulator) services.AddSingleton<MockBillerSimulator>();
        RegisterBillerAdapters(services, typeof(ElectroCoAdapter).Assembly, useMockSimulator);
        services.AddScoped<IBillerAdapterRegistry, BillerAdapterRegistry>();
        return services;
    }

    private static void RegisterBillerAdapters(IServiceCollection services, System.Reflection.Assembly assembly, bool useMockSimulator)
    {
        var adapterTypes = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IBillerAdapter).IsAssignableFrom(type))
            .ToArray();
        foreach (var adapterType in adapterTypes)
        {
            var httpClient = services.AddHttpClient(adapterType.Name, client => client.Timeout = Timeout.InfiniteTimeSpan);
            if (useMockSimulator)
                httpClient.ConfigurePrimaryHttpMessageHandler(provider => provider.GetRequiredService<MockBillerSimulator>())
                    .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
            services.AddTransient(adapterType, provider =>
            {
                var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(adapterType.Name);
                return ActivatorUtilities.CreateInstance(provider, adapterType, client);
            });
            services.AddTransient(typeof(IBillerAdapter), provider => (IBillerAdapter)provider.GetRequiredService(adapterType));
            if (typeof(IBillerInquiryAdapter).IsAssignableFrom(adapterType))
                services.AddTransient(typeof(IBillerInquiryAdapter), provider => (IBillerInquiryAdapter)provider.GetRequiredService(adapterType));
        }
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
