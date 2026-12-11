using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class AquaCoAdapterTests
{
    [Fact]
    public async Task PayAsync_MapsAlreadyPaidCodeToCustomerSafeFailure()
    {
        var handler = new ImmediateStubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<Envelope><Body><PaymentResponse><Code>BILL_ALREADY_PAID</Code></PaymentResponse></Body></Envelope>", Encoding.UTF8, "text/xml")
        });
        var adapter = new AquaCoAdapter(new HttpClient(handler), new("http://aquaco.test/soap", TimeSpan.FromSeconds(10)), NullLogger<AquaCoAdapter>.Instance);

        var result = await adapter.PayAsync(new("WATER", "pay-123", 350m, new Dictionary<string, string> { ["accountNumber"] = "A-123" }));

        Assert.Equal(BillerPaymentOutcome.Failed, result.Outcome);
        Assert.Equal("BILL_ALREADY_PAID", result.ReasonCode);
        Assert.Equal("This water bill has already been paid", result.CustomerMessage);
    }

    [Fact]
    public async Task PayAsync_MapsMalformedXmlToUnknownWithoutLeakingParserError()
    {
        var handler = new ImmediateStubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<not-closed", Encoding.UTF8, "text/xml")
        });
        var adapter = new AquaCoAdapter(new HttpClient(handler), new("http://aquaco.test/soap", TimeSpan.FromSeconds(10)), NullLogger<AquaCoAdapter>.Instance);

        var result = await adapter.PayAsync(new("WATER", "pay-124", 350m, new Dictionary<string, string> { ["accountNumber"] = "A-124" }));

        Assert.Equal(BillerPaymentOutcome.Unknown, result.Outcome);
        Assert.Equal("malformed_response", result.ReasonCode);
        Assert.DoesNotContain("Xml", result.CustomerMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InquireAsync_ReturnsExactBillAmountFromXml()
    {
        string? sentXml = null;
        var handler = new ImmediateStubHttpMessageHandler(request =>
        {
            sentXml = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<Envelope><Body><InquiryResponse><Code>00</Code><BillAmount>245.67</BillAmount><InquiryId>inq-1</InquiryId></InquiryResponse></Body></Envelope>", Encoding.UTF8, "text/xml")
            };
        });
        var adapter = new AquaCoAdapter(new HttpClient(handler), new("http://aquaco.test/pay", TimeSpan.FromSeconds(10)) { InquiryEndpoint = "http://aquaco.test/inquiry" }, NullLogger<AquaCoAdapter>.Instance);

        var result = await adapter.InquireAsync(new("WATER", new Dictionary<string, string> { ["accountNumber"] = "W-2468" }));

        Assert.True(result.Succeeded);
        Assert.Equal(245.67m, result.BillAmount);
        Assert.Equal("inq-1", result.BillerInquiryReference);
        Assert.Contains("InquireWaterBill", sentXml, StringComparison.Ordinal);
        Assert.Contains("W-2468", sentXml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPaymentStatusAsync_UsesOriginalReferenceAndStatusOperation()
    {
        string? sentXml = null;
        var handler = new ImmediateStubHttpMessageHandler(request =>
        {
            sentXml = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<Envelope><Body><PaymentResponse><Code>00</Code></PaymentResponse></Body></Envelope>", Encoding.UTF8, "text/xml")
            };
        });
        var adapter = new AquaCoAdapter(new HttpClient(handler), new("http://aquaco.test/pay", TimeSpan.FromSeconds(10)) { StatusEndpoint = "http://aquaco.test/status" }, NullLogger<AquaCoAdapter>.Instance);

        var result = await adapter.GetPaymentStatusAsync("water-reference-1");

        Assert.Equal(BillerPaymentOutcome.Success, result.Outcome);
        Assert.Contains("GetPaymentStatus", sentXml, StringComparison.Ordinal);
        Assert.Contains("water-reference-1", sentXml, StringComparison.Ordinal);
    }
}

internal sealed class ImmediateStubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(respond(request));
}
