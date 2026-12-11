using System.Net;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class MockBillerSimulatorTests
{
    [Fact]
    public async Task TopUpNetScenario_CanDeliverDuplicateCallbacksOnPurpose()
    {
        var delivered = 0;
        var simulator = new MockBillerSimulator((_, _) => { delivered++; return Task.CompletedTask; });
        simulator.Configure("TopUpNet", new("success", TimeSpan.Zero, DuplicateCallback: true));

        await simulator.SimulateTopUpNetCallbackAsync(new("pay-9", "success"));

        Assert.Equal(2, delivered);
    }

    [Fact]
    public async Task AquaCoScenario_CanReturnItsBillAlreadyPaidProtocolError()
    {
        var simulator = new MockBillerSimulator();
        simulator.Configure("AquaCo", new("failed", TimeSpan.Zero, ErrorCode: "BILL_ALREADY_PAID"));
        using var client = new HttpClient(simulator);

        using var response = await client.GetAsync("http://aquaco.mock/pay");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("BILL_ALREADY_PAID", body, StringComparison.Ordinal);
    }
}
