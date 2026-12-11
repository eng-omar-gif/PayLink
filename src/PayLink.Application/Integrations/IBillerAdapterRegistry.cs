namespace PayLink.Application.Integrations;

/// <summary>Resolves protocol adapters using catalog configuration rather than concrete protocol knowledge.</summary>
public interface IBillerAdapterRegistry
{
    /// <summary>Finds the adapter configured for a biller.</summary>
    /// <param name="adapterKey">Biller's configured adapter key.</param>
    /// <returns>The adapter or null when no integration is registered.</returns>
    IBillerAdapter? Find(string adapterKey);
}
