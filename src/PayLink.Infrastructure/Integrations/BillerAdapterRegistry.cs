using PayLink.Application.Integrations;

namespace PayLink.Infrastructure.Integrations;

/// <summary>Resolves configured adapter keys independently of catalog and Payment Processing code.</summary>
public sealed class BillerAdapterRegistry : IBillerAdapterRegistry
{
    private readonly IReadOnlyDictionary<string, IBillerAdapter> _adapters;

    /// <summary>Creates a registry from all adapter implementations registered with dependency injection.</summary>
    /// <param name="adapters">Registered biller adapters.</param>
    public BillerAdapterRegistry(IEnumerable<IBillerAdapter> adapters)
    {
        var registry = new Dictionary<string, IBillerAdapter>(StringComparer.OrdinalIgnoreCase);
        foreach (var adapter in adapters)
        {
            if (!registry.TryAdd(adapter.AdapterKey, adapter))
            {
                throw new InvalidOperationException($"More than one biller adapter is registered for key '{adapter.AdapterKey}'.");
            }
        }

        _adapters = registry;
    }

    /// <inheritdoc />
    public IBillerAdapter? Find(string adapterKey)
        => !string.IsNullOrWhiteSpace(adapterKey) && _adapters.TryGetValue(adapterKey, out var adapter) ? adapter : null;
}
