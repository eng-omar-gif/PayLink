using PayLink.Domain.Catalog;
using PayLink.Application.Common;

namespace PayLink.Application.Catalog;

/// <summary>Catalog service boundary for customer listing, service validation, and administrator maintenance.</summary>
public interface IBillerCatalogService
{
    /// <summary>Lists active billers and active services with their required inputs.</summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Customer-visible catalog entries.</returns>
    Task<IReadOnlyList<BillerCatalogDto>> ListActiveAsync(CancellationToken cancellationToken = default);
    /// <summary>Retrieves one active service and its required fields for customer inquiry/payment validation.</summary>
    /// <param name="billerCode">Biller code.</param>
    /// <param name="serviceCode">Service code.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The active service or a clear disabled/not-found failure.</returns>
    Task<OperationResult<BillerServiceDto>> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default);
    /// <summary>Validates required service inputs before any biller call or wallet hold.</summary>
    /// <param name="billerCode">Biller code.</param>
    /// <param name="serviceCode">Service code.</param>
    /// <param name="customerInputs">Supplied input values.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The service when valid, or a disabled/missing/invalid input reason.</returns>
    Task<OperationResult<BillerServiceDto>> ValidateNewOperationAsync(string billerCode, string serviceCode, IReadOnlyDictionary<string, string?> customerInputs, CancellationToken cancellationToken = default);
    /// <summary>Adds a biller and records the administrative action through the audit port.</summary>
    /// <param name="request">Biller definition.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for the catalog change.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The created biller or a validation/audit failure.</returns>
    Task<OperationResult<BillerCatalogDto>> AddBillerAsync(AddBillerRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default);
    /// <summary>Updates a biller's mutable details and audits the change.</summary>
    /// <param name="code">Stable biller code.</param>
    /// <param name="request">New mutable details.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for the change.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The updated biller or a failure.</returns>
    Task<OperationResult<BillerCatalogDto>> UpdateBillerAsync(string code, UpdateBillerRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default);
    /// <summary>Disables a biller for new operations and audits the change.</summary>
    /// <param name="code">Biller code.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for disabling.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The disabled biller or a failure.</returns>
    Task<OperationResult<BillerCatalogDto>> DisableBillerAsync(string code, Guid actorId, string reason, CancellationToken cancellationToken = default);
    /// <summary>Adds a service to an existing biller and audits the change.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="request">Service definition.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for the change.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The new service or a failure.</returns>
    Task<OperationResult<BillerServiceDto>> AddServiceAsync(string billerCode, AddBillerServiceRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default);
    /// <summary>Updates service display and amount details and audits the change.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="serviceCode">Stable service code.</param>
    /// <param name="request">Mutable service details.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for the change.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The updated service or a failure.</returns>
    Task<OperationResult<BillerServiceDto>> UpdateServiceAsync(string billerCode, string serviceCode, UpdateBillerServiceRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default);
    /// <summary>Disables a service for new operations and audits the change.</summary>
    /// <param name="billerCode">Owning biller code.</param>
    /// <param name="serviceCode">Service code.</param>
    /// <param name="actorId">Authenticated administrator identifier.</param>
    /// <param name="reason">Reason for disabling.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The disabled service or a failure.</returns>
    Task<OperationResult<BillerServiceDto>> DisableServiceAsync(string billerCode, string serviceCode, Guid actorId, string reason, CancellationToken cancellationToken = default);
}

/// <summary>Persistence boundary for billers and their catalog services.</summary>
public interface IBillerCatalogRepository
{
    /// <summary>Gets all billers and catalog children.</summary>
    Task<IReadOnlyList<Biller>> ListAsync(CancellationToken cancellationToken);
    /// <summary>Gets a biller by code with services and required fields.</summary>
    Task<Biller?> GetByCodeAsync(string code, CancellationToken cancellationToken);
    /// <summary>Adds a biller aggregate.</summary>
    void Add(Biller biller);
    /// <summary>Commits catalog changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Audit integration port for catalog administration; the shared audit module must provide its implementation.</summary>
public interface IBillerCatalogAuditSink
{
    /// <summary>Records who changed which catalog item, when, why, and the change details.</summary>
    /// <param name="actorId">Administrator identifier.</param>
    /// <param name="action">Action name.</param>
    /// <param name="subjectReference">Biller or service reference.</param>
    /// <param name="reason">Administrator-provided reason.</param>
    /// <param name="changeDetails">Non-secret before/after details.</param>
    /// <param name="occurredAt">UTC timestamp.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    Task RecordAdminActionAsync(Guid actorId, string action, string subjectReference, string reason, string changeDetails, DateTimeOffset occurredAt, CancellationToken cancellationToken);
}

/// <summary>Customer-visible biller with its active services.</summary>
public sealed record BillerCatalogDto(Guid Id, string Code, string Name, IReadOnlyList<BillerServiceDto> Services,
    string ProtocolType, string ResponseMode, string AdapterKey, int RequestTimeoutSeconds);
/// <summary>Catalog service details including required field definitions and amount range.</summary>
public sealed record BillerServiceDto(Guid Id, string BillerCode, string Code, string Name, string Category, string AmountMode, decimal MinimumAmount, decimal MaximumAmount, bool IsActive, IReadOnlyList<BillerServiceFieldDto> RequiredFields, Guid BillerId, string AdapterKey);
/// <summary>Customer input field metadata.</summary>
public sealed record BillerServiceFieldDto(string Key, string DisplayName, string DataType, bool IsRequired, string? ValidationPattern, int SortOrder);
/// <summary>New biller configuration.</summary>
public sealed record AddBillerRequest(string Code, string Name, string ProtocolType, string ResponseMode, string AdapterKey, int RequestTimeoutSeconds);
/// <summary>Mutable biller details.</summary>
public sealed record UpdateBillerRequest(string Name, string ProtocolType, string ResponseMode, string AdapterKey, int RequestTimeoutSeconds);
/// <summary>New biller service configuration.</summary>
public sealed record AddBillerServiceRequest(string Code, string Name, string Category, string AmountMode, decimal MinimumAmount, decimal MaximumAmount, IReadOnlyList<BillerServiceFieldDto> RequiredFields);
/// <summary>Mutable biller service details.</summary>
public sealed record UpdateBillerServiceRequest(string Name, string Category, string AmountMode, decimal MinimumAmount, decimal MaximumAmount, IReadOnlyList<BillerServiceFieldDto>? RequiredFields = null);
