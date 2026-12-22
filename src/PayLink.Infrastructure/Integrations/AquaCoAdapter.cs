using System.Globalization;
using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Implements AquaCo's SOAP-style XML-over-HTTP bill inquiry, payment, and status contracts.</summary>
public sealed class AquaCoAdapter(HttpClient client, AquaCoOptions options, ILogger<AquaCoAdapter> logger)
    : HttpBillerAdapterBase(client, options.Timeout, logger), IBillerAdapter, IBillerInquiryAdapter
{
    /// <inheritdoc />
    public string AdapterKey => "AquaCo";

    /// <summary>Submits a water payment using AquaCo's XML request shape.</summary>
    /// <param name="request">Water service, original payment reference, principal, and account inputs.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A normalized biller result.</returns>
    public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var error = ValidatePayment(request);
        if (error is not null)
        {
            return Task.FromResult(InvalidResult(error));
        }

        if (string.IsNullOrWhiteSpace(options.PaymentEndpoint))
        {
            return Task.FromResult(new BillerPaymentResult(BillerPaymentOutcome.Unknown, "endpoint_not_configured", "Payment status is being checked."));
        }

        var account = request.CustomerInputs.TryGetValue("accountNumber", out var value) ? value : null;
        if (string.IsNullOrWhiteSpace(account))
        {
            return Task.FromResult(InvalidResult("Water account number is required."));
        }

        var xml = new XDocument(new XElement("Envelope", new XElement("Body", new XElement("PayWaterBill",
            new XElement("AccountId", account), new XElement("Amount", request.Amount.ToString("0.00", CultureInfo.InvariantCulture)),
            new XElement("ClientReference", request.PaymentReference)))));
        return PostXmlAsync(options.PaymentEndpoint, xml, request.PaymentReference, cancellationToken);
    }

    /// <summary>Inquires about the water bill without moving or holding money.</summary>
    /// <param name="request">Water account input.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The bill amount or a customer-safe inquiry error.</returns>
    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || request.CustomerInputs is null || !request.CustomerInputs.TryGetValue("accountNumber", out var account) || string.IsNullOrWhiteSpace(account))
        {
            return new(false, ReasonCode: "missing_account_number", CustomerMessage: "Water account number is required.");
        }

        if (string.IsNullOrWhiteSpace(options.InquiryEndpoint))
        {
            return new(false, ReasonCode: "inquiry_not_configured", CustomerMessage: "Water inquiry is temporarily unavailable.");
        }

        var xml = new XDocument(new XElement("Envelope", new XElement("Body", new XElement("InquireWaterBill", new XElement("AccountId", account)))));
        try
        {
            using var response = await SendXmlAsync(options.InquiryEndpoint, xml, "inquiry", cancellationToken);
            if (response is null)
            {
                return new(false, ReasonCode: "timeout", CustomerMessage: "Water inquiry is taking longer than expected.");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new(false, ReasonCode: "bill_not_found", CustomerMessage: "No water bill was found for that account.");
            }

            response.EnsureSuccessStatusCode();
            var root = await ReadXmlAsync(response, cancellationToken);
            var code = Value(root, "Code");
            if (code is not ("00" or "SUCCESS"))
            {
                return new(false, ReasonCode: code ?? "inquiry_failed", CustomerMessage: MapError(code));
            }

            if (!decimal.TryParse(Value(root, "BillAmount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0m || decimal.Round(amount, 2) != amount)
            {
                return new(false, ReasonCode: "malformed_response", CustomerMessage: "The water biller returned an unreadable amount.");
            }

            return new(true, amount, BillerInquiryReference: Value(root, "InquiryId"));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Xml.XmlException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "AquaCo inquiry could not be completed. BillerCode={BillerCode}", "AQUACO");
            return new(false, ReasonCode: "inquiry_unavailable", CustomerMessage: "Water bill inquiry is temporarily unavailable.");
        }
    }

    /// <summary>Queries AquaCo for a payment's status using the original PayLink reference only.</summary>
    /// <param name="paymentReference">Original payment reference.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A normalized status without sending a payment.</returns>
    public async Task<BillerPaymentResult> GetPaymentStatusAsync(string paymentReference, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            return InvalidResult("Payment reference is required.");
        }

        var xml = new XDocument(new XElement("Envelope", new XElement("Body", new XElement("GetPaymentStatus", new XElement("ClientReference", paymentReference)))));
        if (string.IsNullOrWhiteSpace(options.StatusEndpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "status_not_configured", "Payment status is being checked.");
        }

        return await PostPaymentXmlAsync(options.StatusEndpoint, xml, paymentReference, cancellationToken);
    }

    private async Task<BillerPaymentResult> PostXmlAsync(string endpoint, XDocument xml, string reference, CancellationToken cancellationToken)
        => await PostPaymentXmlAsync(endpoint, xml, reference, cancellationToken);

    private async Task<BillerPaymentResult> PostPaymentXmlAsync(string endpoint, XDocument xml, string reference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return new(BillerPaymentOutcome.Unknown, "endpoint_not_configured", "Payment status is being checked.");
        }

        try
        {
            using var response = await SendXmlAsync(endpoint, xml, reference, cancellationToken);
            if (response is null)
            {
                return TimeoutResult();
            }

            response.EnsureSuccessStatusCode();
            var root = await ReadXmlAsync(response, cancellationToken);
            var code = Value(root, "Code");
            if (code is "00" or "SUCCESS")
            {
                return new(BillerPaymentOutcome.Success, BillerTransactionReference: Value(root, "TransactionId"));
            }

            if (code is "ACCEPTED" or "PENDING")
            {
                return new(BillerPaymentOutcome.Pending);
            }

            if (code is null)
            {
                return MalformedResult();
            }

            return new(BillerPaymentOutcome.Failed, code, MapError(code));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Xml.XmlException or InvalidOperationException)
        {
            Logger.LogWarning(exception, "AquaCo response failed to parse or transport. BillerCode={BillerCode} PaymentReference={PaymentReference}", "AQUACO", reference);
            return exception is System.Xml.XmlException or InvalidOperationException ? MalformedResult() : TransportResult();
        }
    }

    private async Task<HttpResponseMessage?> SendXmlAsync(string endpoint, XDocument xml, string reference, CancellationToken cancellationToken)
    {
        var content = new StringContent(xml.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml");
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = content };
        return await SendAsync(request, "AQUACO", reference, cancellationToken);
    }

    private static async Task<XElement> ReadXmlAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
        return document.Root ?? throw new System.Xml.XmlException("Response has no root element.");
    }

    private static string? Value(XElement root, string name)
        => root.DescendantsAndSelf().FirstOrDefault(element => element.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    private static string MapError(string? code) => code switch
    {
        "BILL_ALREADY_PAID" => "This water bill has already been paid",
        "BILL_NOT_FOUND" => "No water bill was found for that account.",
        _ => "The water biller refused the payment."
    };
}

/// <summary>Settings for AquaCo's XML endpoints.</summary>
/// <param name="PaymentEndpoint">Payment URL.</param>
/// <param name="Timeout">Per-request timeout.</param>
public sealed record AquaCoOptions(string PaymentEndpoint, TimeSpan Timeout)
{
    /// <summary>Gets or sets optional inquiry URL.</summary>
    public string? InquiryEndpoint { get; init; }
    /// <summary>Gets or sets optional status query URL.</summary>
    public string? StatusEndpoint { get; init; }
}
