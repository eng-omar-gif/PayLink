namespace PayLink.Domain.Catalog;

/// <summary>Describes a configured external biller and the services it offers.</summary>
public sealed class Biller
{
    private readonly List<BillerService> _services = [];

    private Biller() { }

    /// <summary>Creates an active biller with validated integration metadata.</summary>
    /// <param name="id">Stable biller identifier.</param>
    /// <param name="code">Unique biller code used for routing.</param>
    /// <param name="name">Customer-facing biller name.</param>
    /// <param name="protocolType">Human-readable protocol identifier.</param>
    /// <param name="responseMode">Synchronous or asynchronous response mode.</param>
    /// <param name="adapterKey">Registry key for the integration adapter.</param>
    /// <param name="requestTimeoutSeconds">Configured timeout in seconds.</param>
    /// <returns>The new biller.</returns>
    /// <exception cref="ArgumentException">A required string is empty or timeout is invalid.</exception>
    public Biller(Guid id, string code, string name, string protocolType, string responseMode, string adapterKey, int requestTimeoutSeconds)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Biller id is required.", nameof(id));
        }

        Id = id;
        Code = Required(code, nameof(code), 30).ToUpperInvariant();
        Name = Required(name, nameof(name), 100);
        ProtocolType = Required(protocolType, nameof(protocolType), 15);
        ResponseMode = Required(responseMode, nameof(responseMode), 15);
        AdapterKey = Required(adapterKey, nameof(adapterKey), 60);
        if (requestTimeoutSeconds is < 1 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(requestTimeoutSeconds));
        }

        RequestTimeoutSeconds = requestTimeoutSeconds;
        IsActive = true;
    }

    /// <summary>Gets the stable biller identifier.</summary>
    public Guid Id { get; private set; }
    /// <summary>Gets the unique integration and catalog code.</summary>
    public string Code { get; private set; } = string.Empty;
    /// <summary>Gets the customer-facing name.</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>Gets the external protocol label.</summary>
    public string ProtocolType { get; private set; } = string.Empty;
    /// <summary>Gets the response mode, such as Immediate or Callback.</summary>
    public string ResponseMode { get; private set; } = string.Empty;
    /// <summary>Gets the adapter registry key.</summary>
    public string AdapterKey { get; private set; } = string.Empty;
    /// <summary>Gets the per-biller request timeout.</summary>
    public int RequestTimeoutSeconds { get; private set; }
    /// <summary>Gets whether this biller accepts new customer operations.</summary>
    public bool IsActive { get; private set; }
    /// <summary>Gets services offered by this biller.</summary>
    public IReadOnlyCollection<BillerService> Services => _services.AsReadOnly();

    /// <summary>Updates mutable biller details without changing its stable code.</summary>
    /// <param name="name">New display name.</param>
    /// <param name="protocolType">New protocol label.</param>
    /// <param name="responseMode">New response mode.</param>
    /// <param name="adapterKey">New adapter registry key.</param>
    /// <param name="requestTimeoutSeconds">New timeout in seconds.</param>
    public void Update(string name, string protocolType, string responseMode, string adapterKey, int requestTimeoutSeconds)
    {
        Name = Required(name, nameof(name), 100);
        ProtocolType = Required(protocolType, nameof(protocolType), 15);
        ResponseMode = Required(responseMode, nameof(responseMode), 15);
        AdapterKey = Required(adapterKey, nameof(adapterKey), 60);
        if (requestTimeoutSeconds is < 1 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(requestTimeoutSeconds));
        }

        RequestTimeoutSeconds = requestTimeoutSeconds;
    }

    /// <summary>Disables the biller for new inquiries and payments.</summary>
    public void Disable() => IsActive = false;
    /// <summary>Re-enables the biller for new inquiries and payments.</summary>
    public void Enable() => IsActive = true;

    /// <summary>Adds a service after checking that its code is unique for this biller.</summary>
    /// <param name="service">Service definition to add.</param>
    /// <exception cref="ArgumentException">A service with the same code already exists.</exception>
    public void AddService(BillerService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        if (_services.Any(item => string.Equals(item.Code, service.Code, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Service code already exists for this biller.", nameof(service));
        }

        service.AssignBiller(Id);
        _services.Add(service);
    }

    /// <summary>Returns true when the biller and the identified service both accept new operations.</summary>
    /// <param name="serviceId">Service identifier.</param>
    /// <returns>Whether the catalog path is enabled.</returns>
    public bool CanAcceptNewOperation(Guid serviceId) => IsActive && _services.Any(x => x.Id == serviceId && x.IsActive);

    private static string Required(string value, string parameter, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"{parameter} is required and must not exceed {maxLength} characters.", parameter);
        }

        return value.Trim();
    }
}
