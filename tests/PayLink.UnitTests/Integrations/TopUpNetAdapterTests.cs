using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class TopUpNetAdapterTests
{
    [Fact]
    public async Task PayAsync_AcceptedIsPendingNotSuccess()
    {
        string? sentReference = null;
        var handler = new ImmediateStubHttpMessageHandler(request =>
        {
            using var requestJson = JsonDocument.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            sentReference = requestJson.RootElement.GetProperty("reference").GetString();
            return new HttpResponseMessage(HttpStatusCode.Accepted) { Content = new StringContent("{\"status\":\"accepted\"}", Encoding.UTF8, "application/json") };
        });
        var adapter = new TopUpNetAdapter(new HttpClient(handler), new("http://topup.test/pay", "http://paylink.test/callbacks/topupnet", TimeSpan.FromSeconds(10)), NullLogger<TopUpNetAdapter>.Instance);

        var result = await adapter.PayAsync(new("MOBILE", "topup-9", 50m, new Dictionary<string, string> { ["phoneNumber"] = "+201000000000" }));

        Assert.Equal("topup-9", sentReference);
        Assert.Equal(BillerPaymentOutcome.Pending, result.Outcome);
        Assert.Null(result.CustomerMessage);
    }

    [Fact]
    public async Task PayAsync_TimeoutIsUnknownAndDoesNotResubmit()
    {
        var calls = 0;
        var handler = new AsyncStubHttpMessageHandler(async (_, token) =>
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var adapter = new TopUpNetAdapter(new HttpClient(handler), new("http://topup.test/pay", "http://paylink.test/callbacks/topupnet", TimeSpan.FromMilliseconds(30)), NullLogger<TopUpNetAdapter>.Instance);

        var result = await adapter.PayAsync(new("MOBILE", "topup-10", 20m, new Dictionary<string, string> { ["phoneNumber"] = "+201111111111" }));

        Assert.Equal(BillerPaymentOutcome.Unknown, result.Outcome);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetPaymentStatusAsync_UsesOriginalReferenceWithoutAnotherPaymentSubmission()
    {
        var simulator = new MockBillerSimulator();
        simulator.Configure("TopUpNet", new("success", TimeSpan.Zero));
        var options = new TopUpNetOptions("http://topupnet.mock/pay", "http://paylink.mock/api/biller-callbacks/topupnet", TimeSpan.FromSeconds(10))
        {
            StatusEndpoint = "http://topupnet.mock/status"
        };
        var adapter = new TopUpNetAdapter(new HttpClient(simulator), options, NullLogger<TopUpNetAdapter>.Instance);

        var accepted = await adapter.PayAsync(new("MOBILE", "topup-original", 15m, new Dictionary<string, string> { ["phoneNumber"] = "+201000000000" }));
        var finalStatus = await adapter.GetPaymentStatusAsync("topup-original");

        Assert.Equal(BillerPaymentOutcome.Pending, accepted.Outcome);
        Assert.Equal(BillerPaymentOutcome.Success, finalStatus.Outcome);
        Assert.Equal(1, simulator.PaymentSubmissionCount);
        Assert.Equal(1, simulator.StatusQueryCount);
    }
}

internal sealed class AsyncStubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => respond(request, cancellationToken);
}
