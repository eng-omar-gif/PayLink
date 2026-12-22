using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Xml.Linq;
using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Deterministic in-process HTTP simulator for the three mock biller contracts.</summary>
public sealed class MockBillerSimulator : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, MockBillerScenario> _scenarios = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<TopUpNetCallback, CancellationToken, Task>? _topUpCallback;
    private int _paymentSubmissionCount;
    private int _statusQueryCount;

    /// <summary>Gets the number of simulated payment submissions.</summary>
    public int PaymentSubmissionCount => Volatile.Read(ref _paymentSubmissionCount);
    /// <summary>Gets the number of status-only queries.</summary>
    public int StatusQueryCount => Volatile.Read(ref _statusQueryCount);

    /// <summary>Creates an isolated simulator and optional TopUpNet callback receiver.</summary>
    /// <param name="topUpCallback">Callback sink used only by the explicit simulation method.</param>
    public MockBillerSimulator(Func<TopUpNetCallback, CancellationToken, Task>? topUpCallback = null) => _topUpCallback = topUpCallback;

    /// <summary>Sets the behavior for the next matching request to a biller.</summary>
    /// <param name="billerCode">ElectroCo, AquaCo, or TopUpNet.</param>
    /// <param name="scenario">Result, delay, and optional callback behavior.</param>
    public void Configure(string billerCode, MockBillerScenario scenario)
        => _scenarios[billerCode] = scenario;

    /// <summary>Simulates one TopUpNet final callback and optionally repeats it.</summary>
    /// <param name="callback">Final callback payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion after all configured callback deliveries.</returns>
    public async Task SimulateTopUpNetCallbackAsync(TopUpNetCallback callback, CancellationToken cancellationToken = default)
    {
        if (_topUpCallback is null)
        {
            throw new InvalidOperationException("A TopUpNet callback receiver was not configured for the simulator.");
        }

        var scenario = _scenarios.TryGetValue("TopUpNet", out var configured) ? configured : MockBillerScenario.Success;
        if (scenario.Delay > TimeSpan.Zero)
        {
            await Task.Delay(scenario.Delay, cancellationToken);
        }

        await _topUpCallback(callback, cancellationToken);
        if (scenario.DuplicateCallback)
        {
            await _topUpCallback(callback, cancellationToken);
        }
    }

    /// <summary>Sends a simulated HTTP response following the selected biller protocol.</summary>
    /// <param name="request">Adapter request.</param>
    /// <param name="cancellationToken">Adapter timeout/cancellation token.</param>
    /// <returns>Protocol-specific HTTP response.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var billerCode = GetBillerCode(request.RequestUri);
        if (request.RequestUri?.AbsolutePath.Contains("status", StringComparison.OrdinalIgnoreCase) == true)
        {
            Interlocked.Increment(ref _statusQueryCount);
        }
        else if (request.Method == HttpMethod.Post && request.RequestUri?.AbsolutePath.Contains("inquir", StringComparison.OrdinalIgnoreCase) != true)
        {
            Interlocked.Increment(ref _paymentSubmissionCount);
        }

        var scenario = _scenarios.TryGetValue(billerCode, out var configured) ? configured : MockBillerScenario.Success;
        if (scenario.Delay > TimeSpan.Zero)
        {
            await Task.Delay(scenario.Delay, cancellationToken);
        }

        if (scenario.Timeout)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        var isStatus = request.RequestUri?.AbsolutePath.Contains("status", StringComparison.OrdinalIgnoreCase) == true;
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        return billerCode switch
        {
            "AquaCo" => AquaResponse(scenario, path.Contains("inquir", StringComparison.OrdinalIgnoreCase)),
            "TopUpNet" => TopUpResponse(scenario, isStatus),
            _ => ElectroResponse(scenario, path.Contains("inquir", StringComparison.OrdinalIgnoreCase))
        };
    }

    private static string GetBillerCode(Uri? uri)
    {
        var target = $"{uri?.Host}/{uri?.AbsolutePath}";
        if (target.Contains("aqua", StringComparison.OrdinalIgnoreCase))
        {
            return "AquaCo";
        }

        if (target.Contains("topup", StringComparison.OrdinalIgnoreCase))
        {
            return "TopUpNet";
        }

        return "ElectroCo";
    }

    private static HttpResponseMessage ElectroResponse(MockBillerScenario scenario, bool isInquiry)
    {
        var body = scenario.MalformedResponse ? "{bad" : isInquiry
            ? $"{{\"status\":\"success\",\"bill_amount\":{scenario.BillAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"inquiry_reference\":\"mock-electro-inquiry\"}}"
            : scenario.Outcome switch
            {
                "success" => "{\"status\":\"paid\",\"transaction_reference\":\"mock-electro-tx\"}",
                "failed" => "{\"status\":\"failed\",\"code\":\"BILL_REFUSED\"}",
                _ => "{\"status\":\"pending\"}"
            };
        return JsonResponse(body);
    }

    private static HttpResponseMessage TopUpResponse(MockBillerScenario scenario, bool isStatus)
    {
        var status = isStatus ? scenario.Outcome : scenario.Outcome == "failed" ? "failed" : "accepted";
        var code = scenario.ErrorCode ?? "TOPUP_REFUSED";
        var body = scenario.MalformedResponse ? "{bad" : $"{{\"status\":\"{status}\",\"code\":\"{code}\"}}";
        return JsonResponse(body, !isStatus && status == "accepted" ? HttpStatusCode.Accepted : HttpStatusCode.OK);
    }

    private static HttpResponseMessage AquaResponse(MockBillerScenario scenario, bool isInquiry)
    {
        var code = scenario.ErrorCode ?? (scenario.Outcome == "failed" ? "BILL_REFUSED" : "00");
        var responseName = isInquiry ? "InquiryResponse" : "PaymentResponse";
        var response = new XElement(responseName, new XElement("Code", code), new XElement("Message", code == "00" ? "Paid" : "Refused"));
        if (isInquiry)
        {
            response.Add(new XElement(
                "BillAmount",
                scenario.BillAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)));
            response.Add(new XElement("InquiryId", "mock-aqua-inquiry"));
        }
        else
        {
            response.Add(new XElement("TransactionId", "mock-aqua-tx"));
        }

        var xml = scenario.MalformedResponse ? "<Envelope><Body>" : new XDocument(new XElement("Envelope", new XElement("Body", response))).ToString(SaveOptions.DisableFormatting);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(xml, Encoding.UTF8, "text/xml") };
    }

    private static HttpResponseMessage JsonResponse(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}

/// <summary>Configurable simulator response used by integration tests.</summary>
/// <param name="Outcome">success, failed, or pending.</param>
/// <param name="Delay">Optional deterministic response delay.</param>
/// <param name="Timeout">Whether the response should exceed the adapter timeout.</param>
/// <param name="MalformedResponse">Whether to return malformed protocol content.</param>
/// <param name="ErrorCode">Optional biller-specific error code.</param>
/// <param name="DuplicateCallback">Whether the simulator should deliver the final callback twice.</param>
/// <param name="BillAmount">Exact bill amount returned from utility inquiry routes.</param>
public sealed record MockBillerScenario(string Outcome, TimeSpan Delay, bool Timeout = false, bool MalformedResponse = false, string? ErrorCode = null, bool DuplicateCallback = false, decimal BillAmount = 350m)
{
    /// <summary>Gets a normal successful biller response scenario.</summary>
    public static MockBillerScenario Success { get; } = new("success", TimeSpan.Zero);
}
