using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Notifications;
using PayLink.Infrastructure.Notifications;
using PayLink.Infrastructure.Persistence;
using PayLink.Infrastructure.Reconciliation;
using PayLink.Infrastructure.Integrations;
using PayLink.Infrastructure.Configuration;

namespace PayLink.Infrastructure;

public static class NotificationsReconciliationRegistration
{
    /// <summary>
    /// Registers Notifications and Reconciliation. Call it LAST in AddPayLinkInfrastructure: it wraps the payment service and the
    /// callback outcome handler so their outcomes are published as events, which only works when the wrapped registrations already exist.
    /// </summary>
    public static IServiceCollection AddNotificationsAndReconciliation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHostedService<BusinessRuleOverrideLoader>();
        // Notifications
        services.AddSingleton(new NotificationRetrySettings(
            configuration.GetValue("Notifications:MaxAttempts", 4),
            TimeSpan.FromMilliseconds(configuration.GetValue("Notifications:RetryDelayMilliseconds", 500))));
        services.AddSingleton<NotificationRetryService>();
        // The simulator is explicitly opt-in and never becomes a production provider.
        // Until a real SMS/push adapter is configured, the notification service records
        // an undelivered message instead of claiming that it reached a customer.
        services.AddSingleton<MockNotificationSwitches>();
        if (configuration.GetValue<bool>("Notifications:UseMockProviders")
            && !string.Equals(configuration["ASPNETCORE_ENVIRONMENT"], "Production", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var channel in Enum.GetValues<NotificationChannel>())
            {
                services.AddSingleton<INotificationProvider>(sp => new MockNotificationProvider(channel,
                    sp.GetRequiredService<MockNotificationSwitches>(), sp.GetRequiredService<ILogger<MockNotificationProvider>>()));
            }
        }
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton<PaymentEventBus>();
        services.AddSingleton<IPaymentEventPublisher>(sp => sp.GetRequiredService<PaymentEventBus>());
        services.AddHostedService<NotificationDispatcher>();

        var requeryMinutes = configuration.GetSection("BusinessRules:UnknownStatusRequeryMinutes").Get<int[]>() ?? [1, 5, 15];
        if (requeryMinutes.Length != 3 || requeryMinutes.Any(minutes => minutes <= 0))
        {
            throw new InvalidOperationException("BusinessRules:UnknownStatusRequeryMinutes must contain three positive retry delays.");
        }
        services.AddHostedService(sp => new UnknownPaymentRequeryJob(
            sp.GetRequiredService<IServiceScopeFactory>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<ILogger<UnknownPaymentRequeryJob>>(),
            requeryMinutes.Select(minutes => TimeSpan.FromMinutes(minutes)).ToArray()));

        // The payment module publishes events; PaymentService itself is not changed.
        services.AddScoped<IPaymentService>(sp => new EventPublishingPaymentService(
            sp.GetRequiredService<PaymentService>(), sp.GetRequiredService<IPaymentEventPublisher>(),
            sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<IPaymentRepository>()));
        services.AddScoped<ITopUpNetPaymentOutcomeHandler>(sp => new EventPublishingOutcomeHandler(
            sp.GetRequiredService<PaymentService>(), sp.GetRequiredService<IPaymentRepository>(),
            sp.GetRequiredService<IPaymentEventPublisher>(), sp.GetRequiredService<TimeProvider>()));

        // Reconciliation
        services.AddSingleton(new SettlementFileSettings(configuration["Reconciliation:SettlementFolder"]
            ?? Path.Combine(AppContext.BaseDirectory, "settlement-files")));
        services.AddSingleton<ISettlementFileReader, SettlementFileReader>();
        services.AddScoped<IReconciliationRepository, ReconciliationRepository>();
        services.AddScoped<IReconciliationService, ReconciliationService>();
        if (configuration.GetValue("Reconciliation:NightlyEnabled", true))
        {
            services.AddHostedService(sp => new NightlyReconciliationJob(sp.GetRequiredService<IServiceScopeFactory>(),
                sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<ILogger<NightlyReconciliationJob>>(),
                configuration.GetValue("Reconciliation:NightlyHourCairo", 2)));
        }

        return services;
    }
}
