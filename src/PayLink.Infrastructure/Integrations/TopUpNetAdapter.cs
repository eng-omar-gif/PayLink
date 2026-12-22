using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Implements TopUpNet's asynchronous JSON acceptance and status query contract.</summary>
public sealed class TopUpNetAdapter(HttpClient client, TopUpNetOptions options, ILogger<TopUpNetAdapter> logger)
    : HttpBillerAdapterBase(client, options.Timeout, logger), IBillerAdapter
{
    /// <inheritdoc />
    public string AdapterKey => "TopUpNet";

    /// <summary>Submits one top-up request and reports acceptance as Pending.</summary>
    /// <param name="request">Mobile principal, phone input, and unique reference.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Pending for accepted requests; payment is not complete until the final callback/status.</returns>
    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var error = ValidatePayment(request);
        if (error is not null)
        {
            return InvalidResult(error);
        }

        if (string.IsNullOrWhiteSpace(options.CallbackUrl))
        {
            return new(BillerPaymentOutcome.Failed, "callback_not_configured", "Mobile top-up is temporarily unavailable.");
        }

        if (!request.CustomerInputs.TryGetValue("phoneNumber", out var phone) || string.IsNullOrWhiteSpace(phone))
        {
            return InvalidResult("Phone number is required.");
        }

        if (string.IsNullOrWhiteSpace(options.PaymentEndpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "endpoint_not_configured", "Payment status is being checked.");
        }

        var payload = new { service = request.ServiceCode, reference = request.PaymentReference, amount = request.Amount, phoneNumber = phone, callbackUrl = options.CallbackUrl };
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, options.PaymentEndpoint) { Content = JsonContent.Create(payload) };
            using var response = await SendAsync(message, "TOPUPNET", request.PaymentReference, cancellationToken);
            if (response is null)
            {
                return TimeoutResult();
            }

            response.EnsureSuccessStatusCode();
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("status", out var status))
            {
                return MalformedResult();
            }

            return status.GetString()?.ToLowerInvariant() switch
            {
                "accepted" or "pending" => new(BillerPaymentOutcome.Pending),
                "failed" or "rejected" => new(BillerPaymentOutcome.Failed, ReadString(root, "code") ?? "topup_refused", "The mobile top-up was refused."),
                "success" or "paid" => new(BillerPaymentOutcome.Success, BillerTransactionReference: ReadString(root, "transactionReference")),
                _ => MalformedResult()
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "TopUpNet response failed to parse or transport. BillerCode={BillerCode} PaymentReference={PaymentReference}", "TOPUPNET", request.PaymentReference);
            return exception is JsonException or InvalidOperationException ? MalformedResult() : TransportResult();
        }
    }

    /// <summary>Queries TopUpNet status by the original payment reference without submitting another top-up.</summary>
    /// <param name="paymentReference">Original PayLink payment reference.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Final or pending normalized outcome.</returns>
    public async Task<BillerPaymentResult> GetPaymentStatusAsync(string paymentReference, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            return InvalidResult("Payment reference is required.");
        }

        if (string.IsNullOrWhiteSpace(options.StatusEndpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "status_not_configured", "Payment status is being checked.");
        }

        try
        {
            var builder = new UriBuilder(options.StatusEndpoint) { Query = $"reference={Uri.EscapeDataString(paymentReference)}" };
            using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, builder.Uri), "TOPUPNET", paymentReference, cancellationToken);
            if (response is null)
            {
                return TimeoutResult();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new(BillerPaymentOutcome.Pending);
            }

            response.EnsureSuccessStatusCode();
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            return ReadString(root, "status")?.ToLowerInvariant() switch
            {
                "success" or "paid" => new(BillerPaymentOutcome.Success, BillerTransactionReference: ReadString(root, "transactionReference")),
                "failed" or "rejected" => new(BillerPaymentOutcome.Failed, ReadString(root, "code") ?? "topup_refused", "The mobile top-up was refused."),
                "accepted" or "pending" => new(BillerPaymentOutcome.Pending),
                _ => MalformedResult()
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "TopUpNet status response failed to parse or transport. BillerCode={BillerCode} PaymentReference={PaymentReference}", "TOPUPNET", paymentReference);
            return exception is JsonException or InvalidOperationException ? MalformedResult() : TransportResult();
        }
    }

    private static string? ReadString(JsonElement element, string name)
        => element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
}

/// <summary>Settings for TopUpNet endpoints.</summary>
/// <param name="PaymentEndpoint">Top-up submission URL.</param>
/// <param name="CallbackUrl">PayLink callback URL passed to TopUpNet.</param>
/// <param name="Timeout">Per-request timeout.</param>
public sealed record TopUpNetOptions(string PaymentEndpoint, string CallbackUrl, TimeSpan Timeout)
{
    /// <summary>Gets or sets optional status query URL.</summary>
    public string? StatusEndpoint { get; init; }
}
