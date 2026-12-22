using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://+:5224");
var app = builder.Build();
var results = new ConcurrentDictionary<string, (string Status, string Code)>(StringComparer.Ordinal);

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.MapPost("/electroco/inquire", (Dictionary<string, JsonElement> body) =>
    body.Values.Any(value => value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
        ? Results.Ok(new { status = "success", bill_amount = 350.00m, inquiry_reference = "mock-electro-inquiry" })
        : Results.BadRequest(new { status = "failed", code = "METER_REQUIRED" }));
app.MapPost("/electroco/pay", (Dictionary<string, JsonElement> body) =>
{
    var reference = FindString(body, "payment_reference");
    if (reference is not null) results[reference] = ("paid", string.Empty);
    return Results.Ok(new { status = "paid", transaction_reference = $"mock-electro-{reference}" });
});
app.MapGet("/electroco/status", (string payment_reference) => results.TryGetValue(payment_reference, out var result)
    ? Results.Ok(new { status = result.Status, code = result.Code, transaction_reference = $"mock-electro-{payment_reference}" })
    : Results.NotFound());

app.MapPost("/aquaco/inquire", async (HttpRequest request) =>
{
    var xml = await XDocument.LoadAsync(request.Body, LoadOptions.None, request.HttpContext.RequestAborted);
    var account = xml.Descendants("AccountId").FirstOrDefault()?.Value;
    return Results.Text(AquaResponse("InquiryResponse", string.IsNullOrWhiteSpace(account) ? "ACCOUNT_REQUIRED" : "00", true), "text/xml");
});
app.MapPost("/aquaco/pay", async (HttpRequest request) =>
{
    var xml = await XDocument.LoadAsync(request.Body, LoadOptions.None, request.HttpContext.RequestAborted);
    var reference = xml.Descendants("ClientReference").FirstOrDefault()?.Value ?? "unknown";
    results[reference] = ("PAID", string.Empty);
    return Results.Text(AquaResponse("PaymentResponse", "00", false), "text/xml");
});
app.MapGet("/aquaco/status", (string reference) => results.TryGetValue(reference, out var result)
    ? Results.Text(AquaResponse("PaymentResponse", result.Code == "" ? "00" : result.Code, false), "text/xml")
    : Results.NotFound());

app.MapPost("/topupnet/pay", (TopUpRequest body) =>
{
    results[body.Reference] = ("accepted", string.Empty);
    _ = DeliverTopUpCallbackAsync(body, results, app.Configuration);
    return Results.Accepted(value: new { status = "accepted", reference = body.Reference });
});
app.MapGet("/topupnet/status", (string reference) => results.TryGetValue(reference, out var result)
    ? Results.Ok(new { status = result.Status, code = result.Code })
    : Results.NotFound());

app.Run();

static string? FindString(Dictionary<string, JsonElement> body, string name)
    => body.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

static async Task DeliverTopUpCallbackAsync(TopUpRequest request,
    ConcurrentDictionary<string, (string Status, string Code)> results, IConfiguration configuration)
{
    var delaySeconds = Math.Clamp(configuration.GetValue("TopUpNet:CallbackDelaySeconds", 120), 1, 3600);
    var secret = configuration["TopUpNet:CallbackSigningSecret"];
    if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(request.CallbackUrl)) return;

    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
    const string status = "success";
    const string reason = "";
    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    var canonical = string.Join('|', request.Reference, status, reason, timestamp);
    var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    using var client = new HttpClient();
    using var message = new HttpRequestMessage(HttpMethod.Post, request.CallbackUrl)
    {
        Content = JsonContent.Create(new { paymentReference = request.Reference, status, reasonCode = (string?)null })
    };
    message.Headers.TryAddWithoutValidation("X-TopUpNet-Timestamp", timestamp);
    message.Headers.TryAddWithoutValidation("X-TopUpNet-Signature", signature);
    try
    {
        using var response = await client.SendAsync(message);
        if (response.IsSuccessStatusCode) results[request.Reference] = (status, string.Empty);
    }
    catch (HttpRequestException)
    {
        results[request.Reference] = ("failed", "CALLBACK_DELIVERY_FAILED");
    }
}

static string AquaResponse(string name, string code, bool inquiry)
{
    var response = new XElement(name,
        new XElement("Code", code),
        new XElement("Message", code == "00" ? "Paid" : "Refused"));
    if (inquiry)
    {
        response.Add(new XElement("BillAmount", 350.00m.ToString("0.00", CultureInfo.InvariantCulture)));
        response.Add(new XElement("InquiryId", "mock-aqua-inquiry"));
    }
    else
    {
        response.Add(new XElement("TransactionId", "mock-aqua-transaction"));
    }

    return new XDocument(new XElement("Envelope", new XElement("Body", response))).ToString(SaveOptions.DisableFormatting);
}

public sealed record TopUpRequest(string Service, string Reference, decimal Amount, string PhoneNumber, string CallbackUrl);
