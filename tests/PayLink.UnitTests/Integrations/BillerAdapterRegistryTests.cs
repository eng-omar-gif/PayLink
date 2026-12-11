using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class BillerAdapterRegistryTests
{
    [Fact]
    public void Find_ResolvesFourthAdapterWithoutChangingExistingAdapters()
    {
        IBillerAdapter[] adapters = [new FakeAdapter("ElectroCo"), new FakeAdapter("AquaCo"), new FakeAdapter("TopUpNet"), new FakeAdapter("FourthMock")];
        var registry = new BillerAdapterRegistry(adapters);

        Assert.Equal("FourthMock", registry.Find("fourthmock")!.AdapterKey);
        Assert.Equal("ElectroCo", registry.Find("ELECTROCO")!.AdapterKey);
        Assert.Null(registry.Find("unknown"));
    }

    private sealed class FakeAdapter(string key) : IBillerAdapter
    {
        public string AdapterKey => key;
        public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerPaymentResult(BillerPaymentOutcome.Success));
        public Task<BillerPaymentResult> GetPaymentStatusAsync(string paymentReference, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerPaymentResult(BillerPaymentOutcome.Pending));
    }
}
