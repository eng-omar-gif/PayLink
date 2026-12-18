using System.Net;
using System.Text.Json.Schema;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PayLink.IntegrationTests;

public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Health_returns_200()
    {
        var response = await _factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_schema_is_available()
    {
        var response = await _factory.CreateClient().GetAsync("/openapi/v1.json");
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"OpenAPI returned {(int)response.StatusCode}: {body}");
        Assert.Contains("/api/payments", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Customer_wallet_requires_authentication()
    {
        var response = await _factory.CreateClient().GetAsync($"/api/wallets/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void Every_api_request_and_response_type_can_be_exported_to_json_schema()
    {
        var descriptions = _factory.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
            .ApiDescriptionGroups.Items.SelectMany(group => group.Items);
        var options = _factory.Services.GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
        var failures = new List<string>();

        foreach (var description in descriptions)
        {
            var types = description.ParameterDescriptions
                .Select(parameter => parameter.Type)
                .Concat(description.SupportedResponseTypes.Select(response => response.Type))
                .Where(type => type is not null && type != typeof(void) && type != typeof(Task))
                .Distinct();

            foreach (var type in types)
            {
                try { _ = JsonSchemaExporter.GetJsonSchemaAsNode(options, type!); }
                catch (Exception exception) { failures.Add($"{description.ActionDescriptor.DisplayName}: {type}: {exception.Message}"); }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }
}
