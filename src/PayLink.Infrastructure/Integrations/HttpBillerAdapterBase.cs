using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Provides shared validation and timeout handling for HTTP biller adapters.</summary>
public abstract class HttpBillerAdapterBase(HttpClient client, TimeSpan timeout, ILogger logger)
{
    protected HttpClient Client { get; } = client;
    protected ILogger Logger { get; } = logger;
    protected TimeSpan Timeout { get; } = timeout > TimeSpan.Zero ? timeout : throw new ArgumentOutOfRangeException(nameof(timeout));

    protected async Task<HttpResponseMessage?> SendAsync(HttpRequestMessage request, string billerCode, string reference, CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(Timeout);
        using (request)
        {
            try
            {
                return await Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeoutSource.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Logger.LogWarning("Biller request timed out. BillerCode={BillerCode} PaymentReference={PaymentReference}", billerCode, reference);
                return null;
            }
            catch (HttpRequestException exception)
            {
                Logger.LogWarning(exception, "Biller transport failed. BillerCode={BillerCode} PaymentReference={PaymentReference}", billerCode, reference);
                throw;
            }
        }
    }

    protected static string? ValidatePayment(BillerPaymentRequest request)
    {
        if (request is null)
        {
            return "Payment request is required.";
        }

        if (string.IsNullOrWhiteSpace(request.ServiceCode))
        {
            return "Service code is required.";
        }

        if (string.IsNullOrWhiteSpace(request.PaymentReference) || request.PaymentReference.Trim().Length > 100)
        {
            return "Payment reference is required and must not exceed 100 characters.";
        }

        if (request.Amount <= 0m || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return "Payment amount must be positive EGP with at most two decimal places.";
        }

        if (request.CustomerInputs is null)
        {
            return "Customer inputs are required.";
        }

        return null;
    }

    protected static BillerPaymentResult TimeoutResult() => new(BillerPaymentOutcome.Unknown, "timeout", "Payment status is being checked.");
    protected static BillerPaymentResult TransportResult() => new(BillerPaymentOutcome.Unknown, "transport_error", "Payment status is being checked.");
    protected static BillerPaymentResult MalformedResult() => new(BillerPaymentOutcome.Unknown, "malformed_response", "The biller returned an unreadable response.");
    protected static BillerPaymentResult InvalidResult(string reason) => new(BillerPaymentOutcome.Failed, "invalid_request", reason);
}
