using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Implements ElectroCo's signed REST/JSON API v2 and exact piaster conversion.</summary>
public sealed class ElectroCoAdapter(HttpClient client, ElectroCoOptions options, ILogger<ElectroCoAdapter> logger)
    : HttpBillerAdapterBase(client, options.Timeout, logger), IBillerAdapter, IBillerInquiryAdapter
{
    private const string InquiryReference = "inquiry";
    private const string ZeroPiasters = "0";

    /// <inheritdoc />
    public string AdapterKey => "ElectroCo";

    /// <summary>Sends a signed v2 payment request with amount expressed in piasters.</summary>
    /// <param name="request">Payment principal in EGP and the meter number.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Normalized success, refusal, or Unknown result.</returns>
    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidatePayment(request);
        if (validationError is not null)
        {
            return InvalidResult(validationError);
        }

        if (!HasValidFieldNames())
        {
            return new(BillerPaymentOutcome.Failed, "integration_not_configured", "Electricity payment is temporarily unavailable.");
        }

        if (string.IsNullOrWhiteSpace(options.PaymentEndpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "endpoint_not_configured", "Payment status is being checked.");
        }

        if (!request.CustomerInputs.TryGetValue("meterNumber", out var meter) || string.IsNullOrWhiteSpace(meter))
        {
            return InvalidResult("Meter number is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningSecret))
        {
            return new(BillerPaymentOutcome.Failed, "signing_not_configured", "Electricity payment is temporarily unavailable.");
        }

        var piasters = request.Amount * 100m;
        if (decimal.Truncate(piasters) != piasters || piasters > long.MaxValue)
        {
            return InvalidResult("Payment amount cannot be represented in piasters.");
        }

        var piasterText = decimal.ToInt64(piasters).ToString(CultureInfo.InvariantCulture);
        var signature = CreateSignature(request.PaymentReference, meter, piasterText);
        var payload = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [options.MeterFieldName] = meter,
            [options.AmountFieldName] = decimal.ToInt64(piasters),
            [options.ReferenceFieldName] = request.PaymentReference,
            [options.SignatureFieldName] = signature
        };

        return await SendAndMapAsync(options.PaymentEndpoint, payload, request.PaymentReference, signature, cancellationToken);
    }

    /// <summary>Inquires about an electricity bill using its meter number.</summary>
    /// <param name="request">Service and meter details.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The exact bill amount or a safe inquiry error.</returns>
    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || request.CustomerInputs is null || !request.CustomerInputs.TryGetValue("meterNumber", out var meter) || string.IsNullOrWhiteSpace(meter))
        {
            return new(false, ReasonCode: "missing_meter_number", CustomerMessage: "Meter number is required.");
        }

        if (string.IsNullOrWhiteSpace(options.InquiryEndpoint))
        {
            return new(false, ReasonCode: "inquiry_not_configured", CustomerMessage: "Electricity inquiry is temporarily unavailable.");
        }

        if (!HasValidFieldNames())
        {
            return new(false, ReasonCode: "integration_not_configured", CustomerMessage: "Electricity inquiry is temporarily unavailable.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningSecret))
        {
            return new(false, ReasonCode: "signing_not_configured", CustomerMessage: "Electricity inquiry is temporarily unavailable.");
        }

        var signature = CreateSignature(InquiryReference, meter, ZeroPiasters);
        var payload = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [options.MeterFieldName] = meter,
            [options.ReferenceFieldName] = InquiryReference,
            [options.SignatureFieldName] = signature
        };
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, options.InquiryEndpoint) { Content = JsonContent.Create(payload) };
            message.Headers.TryAddWithoutValidation(options.SignatureHeaderName, signature);
            using var response = await SendAsync(message, "ELECTROCO", "inquiry", cancellationToken);
            if (response is null)
            {
                return new(false, ReasonCode: "timeout", CustomerMessage: "Electricity inquiry is taking longer than expected.");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new(false, ReasonCode: "bill_not_found", CustomerMessage: "No electricity bill was found for that meter number.");
            }

            response.EnsureSuccessStatusCode();
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (root.TryGetProperty("status", out var status) && status.GetString()?.Equals("failed", StringComparison.OrdinalIgnoreCase) == true)
            {
                return new(false, ReasonCode: "inquiry_failed", CustomerMessage: "Electricity bill inquiry could not be completed.");
            }

            if (!root.TryGetProperty("bill_amount", out var amountElement) || !amountElement.TryGetDecimal(out var amount) || amount <= 0m || decimal.Round(amount, 2) != amount)
            {
                return new(false, ReasonCode: "malformed_response", CustomerMessage: "The biller returned an unreadable bill amount.");
            }

            return new(true, amount, BillerInquiryReference: OptionalString(root, "inquiry_reference"));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "ElectroCo inquiry failed to parse or transport. BillerCode={BillerCode}", "ELECTROCO");
            return new(false, ReasonCode: "inquiry_unavailable", CustomerMessage: "Electricity bill inquiry is temporarily unavailable.");
        }
    }

    /// <summary>Looks up the result of an already-submitted payment using its original reference.</summary>
    /// <param name="paymentReference">Original PayLink reference.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A normalized status; this operation never submits a payment.</returns>
    public Task<BillerPaymentResult> GetPaymentStatusAsync(string paymentReference, CancellationToken cancellationToken = default)
        => string.IsNullOrWhiteSpace(options.StatusEndpoint)
            ? Task.FromResult(new BillerPaymentResult(BillerPaymentOutcome.Unknown, "status_not_configured", "Payment status is being checked."))
            : SendStatusAsync(options.StatusEndpoint, paymentReference, cancellationToken);

    private async Task<BillerPaymentResult> SendAndMapAsync(string endpoint, object payload, string reference, string signature, CancellationToken cancellationToken)
    {
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(payload) };
            message.Headers.TryAddWithoutValidation(options.SignatureHeaderName, signature);
            using var response = await SendAsync(message, "ELECTROCO", reference, cancellationToken);
            if (response is null)
            {
                return TimeoutResult();
            }

            response.EnsureSuccessStatusCode();
            return await ParsePaymentAsync(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "ElectroCo payment response failed to parse. BillerCode={BillerCode} PaymentReference={PaymentReference}", "ELECTROCO", reference);
            return exception is JsonException or InvalidOperationException ? MalformedResult() : TransportResult();
        }
    }

    private async Task<BillerPaymentResult> SendStatusAsync(string endpoint, string reference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return InvalidResult("Payment reference is required.");
        }

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "status_not_configured", "Payment status is being checked.");
        }

        if (string.IsNullOrWhiteSpace(options.SignatureHeaderName) || string.IsNullOrWhiteSpace(options.ReferenceFieldName))
        {
            return new(BillerPaymentOutcome.Unknown, "integration_not_configured", "Payment status is being checked.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningSecret))
        {
            return new(BillerPaymentOutcome.Unknown, "signing_not_configured", "Payment status is being checked.");
        }

        try
        {
            var uri = new UriBuilder(endpoint);
            uri.Query = $"{Uri.EscapeDataString(options.ReferenceFieldName)}={Uri.EscapeDataString(reference)}";
            using var message = new HttpRequestMessage(HttpMethod.Get, uri.Uri);
            message.Headers.TryAddWithoutValidation(options.SignatureHeaderName, CreateSignature(reference, string.Empty, ZeroPiasters));
            using var response = await SendAsync(message, "ELECTROCO", reference, cancellationToken);
            if (response is null)
            {
                return TimeoutResult();
            }

            response.EnsureSuccessStatusCode();
            return await ParsePaymentAsync(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "ElectroCo status lookup failed. BillerCode={BillerCode} PaymentReference={PaymentReference}", "ELECTROCO", reference);
            return exception is JsonException or InvalidOperationException ? MalformedResult() : TransportResult();
        }
    }

    private static async Task<BillerPaymentResult> ParsePaymentAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = document.RootElement;
        var status = OptionalString(root, "status");
        return status?.ToLowerInvariant() switch
        {
            "paid" or "success" => new(BillerPaymentOutcome.Success, BillerTransactionReference: OptionalString(root, "transaction_reference")),
            "failed" or "rejected" => new(BillerPaymentOutcome.Failed, OptionalString(root, "code") ?? "payment_refused", "The electricity biller refused the payment."),
            "accepted" or "pending" => new(BillerPaymentOutcome.Pending),
            _ => MalformedResult()
        };
    }

    private static string? OptionalString(JsonElement root, string name)
        => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private string CreateSignature(string reference, string meter, string piasters)
    {
        var canonical = string.Join('|', reference, meter, piasters);
        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.SigningSecret), Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    private bool HasValidFieldNames()
        => !string.IsNullOrWhiteSpace(options.MeterFieldName)
            && !string.IsNullOrWhiteSpace(options.AmountFieldName)
            && !string.IsNullOrWhiteSpace(options.ReferenceFieldName)
            && !string.IsNullOrWhiteSpace(options.SignatureFieldName)
            && !string.IsNullOrWhiteSpace(options.SignatureHeaderName);
}

/// <summary>Settings for ElectroCo API v2. Field names and signing secret are external configuration.</summary>
/// <param name="PaymentEndpoint">Payment resource URL.</param>
/// <param name="Timeout">Per-request timeout.</param>
/// <param name="SigningSecret">HMAC secret; supply from secret configuration, never source control.</param>
/// <param name="MeterFieldName">Configured v2 meter property name.</param>
/// <param name="AmountFieldName">Configured v2 piaster amount property name.</param>
/// <param name="ReferenceFieldName">Configured v2 payment reference property name.</param>
/// <param name="SignatureFieldName">Configured v2 signature property name.</param>
public sealed record ElectroCoOptions(string PaymentEndpoint, TimeSpan Timeout, string SigningSecret, string MeterFieldName, string AmountFieldName, string ReferenceFieldName, string SignatureFieldName)
{
    /// <summary>Gets the configured HTTP header used to sign all ElectroCo API v2 requests.</summary>
    public string SignatureHeaderName { get; init; } = "X-ElectroCo-Signature";
    /// <summary>Gets or sets the optional bill inquiry URL.</summary>
    public string? InquiryEndpoint { get; init; }
    /// <summary>Gets or sets the optional status query URL.</summary>
    public string? StatusEndpoint { get; init; }
}
