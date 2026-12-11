using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class ElectroCoAdapterTests
{
    [Fact]
    public async Task PayAsync_UsesV2NamesConvertsPoundsToPiastersAndSignsExactCanonicalValue()
    {
        string? body = null;
        var handler = new ImmediateStubHttpMessageHandler(request =>
        {
            body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"status\":\"paid\"}", Encoding.UTF8, "application/json") };
        });
        var options = new ElectroCoOptions("http://electro.test/v2/pay", TimeSpan.FromSeconds(10), "test-secret", "subscriber_meter", "amount_piasters", "client_reference", "request_signature");
        var adapter = new ElectroCoAdapter(new HttpClient(handler), options, NullLogger<ElectroCoAdapter>.Instance);

        var result = await adapter.PayAsync(new("ELECTRICITY", "pay-200", 12.34m, new Dictionary<string, string> { ["meterNumber"] = "M-77" }));

        Assert.Equal(BillerPaymentOutcome.Success, result.Outcome);
        using var json = JsonDocument.Parse(body!);
        Assert.Equal("M-77", json.RootElement.GetProperty("subscriber_meter").GetString());
        Assert.Equal(1234, json.RootElement.GetProperty("amount_piasters").GetInt32());
        Assert.Equal("pay-200", json.RootElement.GetProperty("client_reference").GetString());
        var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("test-secret"), Encoding.UTF8.GetBytes("pay-200|M-77|1234"))).ToLowerInvariant();
        Assert.Equal(expected, json.RootElement.GetProperty("request_signature").GetString());
    }

    [Fact]
    public async Task PayAsync_ReportsTimeoutAsUnknown()
    {
        var handler = new AsyncStubHttpMessageHandler(async (_, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var adapter = new ElectroCoAdapter(new HttpClient(handler), new("http://electro.test/v2/pay", TimeSpan.FromMilliseconds(30), "test-secret", "meter", "amount_piasters", "reference", "signature"), NullLogger<ElectroCoAdapter>.Instance);

        var result = await adapter.PayAsync(new("ELECTRICITY", "late-1", 10m, new Dictionary<string, string> { ["meterNumber"] = "M-1" }));

        Assert.Equal(BillerPaymentOutcome.Unknown, result.Outcome);
        Assert.Equal("timeout", result.ReasonCode);
    }

    [Fact]
    public async Task InquiryAndStatusRequests_AreSignedAndStatusUsesOriginalReferenceWithoutPaymentResubmit()
    {
        var requests = new List<(HttpMethod Method, Uri? Uri, string? Signature)>();
        var handler = new ImmediateStubHttpMessageHandler(request =>
        {
            requests.Add((request.Method, request.RequestUri, request.Headers.GetValues("X-ElectroCo-Signature").SingleOrDefault()));
            var body = request.Method == HttpMethod.Get ? "{\"status\":\"paid\"}" : "{\"bill_amount\":12.34,\"inquiry_reference\":\"inq-1\"}";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        });
        var options = new ElectroCoOptions("http://electro.test/v2/pay", TimeSpan.FromSeconds(10), "test-secret", "subscriber_meter", "amount_piasters", "client_reference", "request_signature")
        {
            InquiryEndpoint = "http://electro.test/v2/inquiry",
            StatusEndpoint = "http://electro.test/v2/status"
        };
        var adapter = new ElectroCoAdapter(new HttpClient(handler), options, NullLogger<ElectroCoAdapter>.Instance);

        var inquiry = await adapter.InquireAsync(new("ELECTRICITY", new Dictionary<string, string> { ["meterNumber"] = "M-77" }));
        var status = await adapter.GetPaymentStatusAsync("original-ref");

        Assert.True(inquiry.Succeeded);
        Assert.Equal(12.34m, inquiry.BillAmount);
        Assert.Equal(BillerPaymentOutcome.Success, status.Outcome);
        Assert.Equal(2, requests.Count);
        Assert.Equal(HttpMethod.Post, requests[0].Method);
        Assert.Equal(HttpMethod.Get, requests[1].Method);
        Assert.Contains("client_reference=original-ref", requests[1].Uri!.Query, StringComparison.Ordinal);
        Assert.Equal(Sign("inquiry|M-77|0"), requests[0].Signature);
        Assert.Equal(Sign("original-ref||0"), requests[1].Signature);
    }

    [Fact]
    public async Task ElectroCoTwelveSecondAnswer_ReturnsUnknownAtTenSecondsAndLaterStatusUsesSameReference()
    {
        var simulator = new MockBillerSimulator();
        simulator.Configure("ElectroCo", new("success", TimeSpan.FromSeconds(12)));
        var options = new ElectroCoOptions("http://electroco.mock/pay", TimeSpan.FromSeconds(10), "test-secret", "meter_id", "amount_in_piasters", "payment_reference", "signature")
        {
            StatusEndpoint = "http://electroco.mock/status"
        };
        var adapter = new ElectroCoAdapter(new HttpClient(simulator), options, NullLogger<ElectroCoAdapter>.Instance);

        var timedOut = await adapter.PayAsync(new("ELECTRICITY", "late-payment-ref", 10m, new Dictionary<string, string> { ["meterNumber"] = "123456" }));
        simulator.Configure("ElectroCo", MockBillerScenario.Success);
        var lateStatus = await adapter.GetPaymentStatusAsync("late-payment-ref");

        Assert.Equal(BillerPaymentOutcome.Unknown, timedOut.Outcome);
        Assert.Equal("timeout", timedOut.ReasonCode);
        Assert.Equal(BillerPaymentOutcome.Success, lateStatus.Outcome);
        Assert.Equal(1, simulator.PaymentSubmissionCount);
        Assert.Equal(1, simulator.StatusQueryCount);
    }

    private static string Sign(string canonical)
        => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("test-secret"), Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
}
