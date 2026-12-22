using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Catalog;
using PayLink.Application.Fees;
using PayLink.Application.Integrations;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;
using PayLink.Application.Support;
using PayLink.Application.Wallet;
using PayLink.Domain.Fees;
using PayLink.Infrastructure.Configuration;
using PayLink.Infrastructure.Integrations;
using PayLink.Infrastructure.Persistence;

namespace PayLink.Infrastructure;

/// <summary>Registers infrastructure implementations behind the application contracts.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddPayLinkInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AddPersistence(services, configuration);
        AddAccountsWalletAndSupport(services);
        AddCatalogAndFees(services, configuration);
        AddPaymentProcessing(services, configuration);
        services.AddBillerIntegrations(configuration);

        // This is intentionally last: event-publishing decorators wrap the payment
        // service and callback handler registered by AddPaymentProcessing.
        services.AddNotificationsAndReconciliation(configuration);

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<PayLinkDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<WalletRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IBillerCatalogRepository, BillerCatalogRepository>();
        services.AddScoped<IBillerCallbackInboxRepository, BillerCallbackInboxRepository>();
        services.AddScoped<ISupportTicketRepository, SupportTicketRepository>();
        services.AddScoped<IRefundRepository, RefundRepository>();
        services.AddScoped<IAdminBusinessRuleService, AdminBusinessRuleService>();
        services.AddScoped<PayLink.Application.Catalog.IBillerCatalogAuditSink, AdminAuditRepository>();
    }

    private static void AddAccountsWalletAndSupport(IServiceCollection services)
    {
        // One repository owns the wallet, ledger, holds, and account persistence
        // operations so they can share the same EF Core unit of work.
        services.AddScoped<IAccountRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IWalletRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<ILedgerRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IFundHoldRepository>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IAgentFundingAuthorizer>(sp => sp.GetRequiredService<WalletRepository>());
        services.AddScoped<IWalletUnitOfWork>(sp => sp.GetRequiredService<WalletRepository>());

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IWalletService, WalletService>();
        services.AddScoped<ISupportService, SupportService>();
        services.AddScoped<IRefundService, RefundService>();
    }

    private static void AddCatalogAndFees(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IBillerCatalogService, BillerCatalogService>();
        services.AddSingleton<RuntimeBusinessRuleStore>();
        services.AddSingleton<IFeeRuleProvider, ConfigurationFeeRuleProvider>();
        services.AddSingleton(new CommissionRule(
            configuration.GetValue("BusinessRules:CommissionRate", 0.40m)));
        services.AddScoped<IFeeService, FeeService>();
    }

    private static void AddPaymentProcessing(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<PaymentService>();
        services.AddScoped<IPaymentService>(sp => sp.GetRequiredService<PaymentService>());
        services.AddScoped<ITopUpNetPaymentOutcomeHandler>(sp => sp.GetRequiredService<PaymentService>());

        var risk = configuration.GetSection("BusinessRules");
        services.AddSingleton(new FraudRuleSettings(
            risk.GetValue("MinimumPayment", 5m),
            risk.GetValue("MaximumPayment", 10000m),
            risk.GetValue("Velocity:MaximumAttempts", 5),
            risk.GetValue("Velocity:WindowSeconds", 60),
            risk.GetValue("Velocity:BlockMinutes", 10),
            risk.GetValue("DailyPaymentLimits:Basic", 5000m),
            risk.GetValue("DailyPaymentLimits:Verified", 30000m)));

        services.AddScoped<IFraudCheckService, FraudCheckService>();
        services.AddSingleton(new PaymentProcessingSettings(
            TimeSpan.FromSeconds(configuration.GetValue("BusinessRules:BillerTimeoutSeconds", 10))));
        services.AddSingleton<IDailyPaymentLimitPolicy>(sp => new ConfigurationDailyPaymentLimitPolicy(
            sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<RuntimeBusinessRuleStore>()));
        services.AddSingleton(TimeProvider.System);
    }

    private static IServiceCollection AddBillerIntegrations(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        RegisterElectroCo(services, configuration.GetSection("BillerIntegrations:ElectroCo"));
        RegisterAquaCo(services, configuration.GetSection("BillerIntegrations:AquaCo"));
        RegisterTopUpNet(services, configuration.GetSection("BillerIntegrations:TopUpNet"));

        var useMockSimulator = configuration.GetValue("BillerIntegrations:UseMockSimulator", false);
        if (useMockSimulator)
        {
            services.AddSingleton<MockBillerSimulator>();
        }

        RegisterBillerAdapters(services, typeof(ElectroCoAdapter).Assembly, useMockSimulator);
        services.AddScoped<IBillerAdapterRegistry, BillerAdapterRegistry>();
        return services;
    }

    private static void RegisterElectroCo(IServiceCollection services, IConfigurationSection section)
    {
        services.AddSingleton(new ElectroCoOptions(
            section["PaymentEndpoint"] ?? string.Empty,
            TimeSpan.FromSeconds(section.GetValue("TimeoutSeconds", 10)),
            section["SigningSecret"] ?? string.Empty,
            section["MeterFieldName"] ?? "meter_id",
            section["AmountFieldName"] ?? "amount_in_piasters",
            section["ReferenceFieldName"] ?? "payment_reference",
            section["SignatureFieldName"] ?? "signature")
        {
            InquiryEndpoint = section["InquiryEndpoint"],
            StatusEndpoint = section["StatusEndpoint"],
            SignatureHeaderName = section["SignatureHeaderName"] ?? "X-ElectroCo-Signature"
        });
    }

    private static void RegisterAquaCo(IServiceCollection services, IConfigurationSection section)
    {
        services.AddSingleton(new AquaCoOptions(
            section["PaymentEndpoint"] ?? string.Empty,
            TimeSpan.FromSeconds(section.GetValue("TimeoutSeconds", 10)))
        {
            InquiryEndpoint = section["InquiryEndpoint"],
            StatusEndpoint = section["StatusEndpoint"]
        });
    }

    private static void RegisterTopUpNet(IServiceCollection services, IConfigurationSection section)
    {
        services.AddSingleton(new TopUpNetOptions(
            section["PaymentEndpoint"] ?? string.Empty,
            section["CallbackUrl"] ?? string.Empty,
            TimeSpan.FromSeconds(section.GetValue("TimeoutSeconds", 10)))
        {
            StatusEndpoint = section["StatusEndpoint"]
        });
    }

    private static void RegisterBillerAdapters(
        IServiceCollection services,
        Assembly assembly,
        bool useMockSimulator)
    {
        // Adapters are discovered from the integration assembly so a new biller
        // can be added without adding another service-registration block here.
        var adapterTypes = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false }
                && typeof(IBillerAdapter).IsAssignableFrom(type))
            .ToArray();

        foreach (var adapterType in adapterTypes)
        {
            var httpClient = services.AddHttpClient(
                adapterType.Name,
                client => client.Timeout = Timeout.InfiniteTimeSpan);

            if (useMockSimulator)
            {
                httpClient
                    .ConfigurePrimaryHttpMessageHandler(provider =>
                        provider.GetRequiredService<MockBillerSimulator>())
                    .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
            }

            services.AddTransient(adapterType, provider =>
            {
                var client = provider.GetRequiredService<IHttpClientFactory>()
                    .CreateClient(adapterType.Name);
                return ActivatorUtilities.CreateInstance(provider, adapterType, client);
            });

            services.AddTransient(
                typeof(IBillerAdapter),
                provider => (IBillerAdapter)provider.GetRequiredService(adapterType));

            if (typeof(IBillerInquiryAdapter).IsAssignableFrom(adapterType))
            {
                services.AddTransient(
                    typeof(IBillerInquiryAdapter),
                    provider => (IBillerInquiryAdapter)provider.GetRequiredService(adapterType));
            }
        }
    }
}

internal sealed class ConfigurationDailyPaymentLimitPolicy(IConfiguration configuration, RuntimeBusinessRuleStore store)
    : IDailyPaymentLimitPolicy
{
    public decimal GetLimit(PayLink.Domain.Accounts.VerificationLevel level)
    {
        var key = level == PayLink.Domain.Accounts.VerificationLevel.Verified
            ? "Verified"
            : "Basic";
        var amount = decimal.TryParse(store.Get($"DailyPaymentLimits:{key}"), System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var overrideAmount)
            ? overrideAmount
            : configuration.GetValue<decimal?>( $"BusinessRules:DailyPaymentLimits:{key}");

        return amount is > 0m
            ? amount.Value
            : throw new InvalidOperationException(
                $"BusinessRules:DailyPaymentLimits:{key} must be configured as a positive EGP amount.");
    }
}
