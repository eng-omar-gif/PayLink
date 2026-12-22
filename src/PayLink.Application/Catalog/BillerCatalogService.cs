using System.Text.Json;
using PayLink.Application.Common;
using PayLink.Domain.Catalog;

namespace PayLink.Application.Catalog;

/// <summary>Implements active-catalog reads, service input validation, and audited catalog administration.</summary>
public sealed class BillerCatalogService(
    IBillerCatalogRepository repository,
    IEnumerable<IBillerCatalogAuditSink> auditSinks,
    TimeProvider timeProvider) : IBillerCatalogService
{
    private readonly IBillerCatalogAuditSink? _auditSink = SelectAuditSink(auditSinks);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BillerCatalogDto>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        var billers = await repository.ListAsync(cancellationToken);
        return billers.Where(x => x.IsActive).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => Map(x, x.Services.Where(service => service.IsActive))).ToArray();
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerServiceDto>> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(billerCode) || string.IsNullOrWhiteSpace(serviceCode))
        {
            return OperationResult<BillerServiceDto>.Failure("invalid_catalog_key", "Biller and service codes are required.");
        }

        var biller = await repository.GetByCodeAsync(billerCode, cancellationToken);
        if (biller is null)
        {
            return OperationResult<BillerServiceDto>.Failure("biller_not_found", "Biller was not found.");
        }

        if (!biller.IsActive)
        {
            return OperationResult<BillerServiceDto>.Failure("biller_disabled", "This biller is disabled for new inquiries and payments.");
        }

        var service = biller.Services.SingleOrDefault(x => x.Code.Equals(serviceCode, StringComparison.OrdinalIgnoreCase));
        if (service is null)
        {
            return OperationResult<BillerServiceDto>.Failure("service_not_found", "Service was not found.");
        }

        if (!service.IsActive)
        {
            return OperationResult<BillerServiceDto>.Failure("service_disabled", "This service is disabled for new inquiries and payments.");
        }

        return OperationResult<BillerServiceDto>.Success(Map(biller, service));
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerServiceDto>> ValidateNewOperationAsync(string billerCode, string serviceCode, IReadOnlyDictionary<string, string?> customerInputs, CancellationToken cancellationToken = default)
    {
        if (customerInputs is null)
        {
            return OperationResult<BillerServiceDto>.Failure("invalid_customer_inputs", "Customer input values are required.");
        }

        var active = await GetActiveServiceAsync(billerCode, serviceCode, cancellationToken);
        if (!active.Succeeded)
        {
            return active;
        }

        var biller = await repository.GetByCodeAsync(billerCode, cancellationToken);
        var service = biller!.Services.Single(x => x.Code.Equals(serviceCode, StringComparison.OrdinalIgnoreCase));
        var missing = service.ValidateCustomerInputs(customerInputs);
        return missing is null ? active : OperationResult<BillerServiceDto>.Failure("invalid_customer_inputs", missing);
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerCatalogDto>> AddBillerAsync(AddBillerRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerCatalogDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        try
        {
            if (await repository.GetByCodeAsync(request.Code, cancellationToken) is not null)
            {
                return OperationResult<BillerCatalogDto>.Failure("biller_code_exists", "Biller code already exists.");
            }

            var biller = new Biller(Guid.NewGuid(), request.Code, request.Name, request.ProtocolType, request.ResponseMode, request.AdapterKey, request.RequestTimeoutSeconds);
            await RecordAuditAsync(actorId, "BillerAdded", biller.Code, reason, JsonSerializer.Serialize(new { biller.Name, biller.ProtocolType, biller.ResponseMode, biller.AdapterKey, biller.RequestTimeoutSeconds }), cancellationToken);
            repository.Add(biller);
            await repository.SaveChangesAsync(cancellationToken);
            return OperationResult<BillerCatalogDto>.Success(Map(biller, []));
        }
        catch (ArgumentException exception)
        {
            return OperationResult<BillerCatalogDto>.Failure("invalid_biller", exception.Message);
        }
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerCatalogDto>> UpdateBillerAsync(string code, UpdateBillerRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerCatalogDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        var biller = await repository.GetByCodeAsync(code, cancellationToken);
        if (biller is null)
        {
            return OperationResult<BillerCatalogDto>.Failure("biller_not_found", "Biller was not found.");
        }

        var before = new { biller.Name, biller.ProtocolType, biller.ResponseMode, biller.AdapterKey, biller.RequestTimeoutSeconds };
        try
        {
            biller.Update(request.Name, request.ProtocolType, request.ResponseMode, request.AdapterKey, request.RequestTimeoutSeconds);
        }
        catch (ArgumentException exception)
        {
            return OperationResult<BillerCatalogDto>.Failure("invalid_biller", exception.Message);
        }
        await RecordAuditAsync(actorId, "BillerUpdated", biller.Code, reason, JsonSerializer.Serialize(new { Before = before, After = new { biller.Name, biller.ProtocolType, biller.ResponseMode, biller.AdapterKey, biller.RequestTimeoutSeconds } }), cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return OperationResult<BillerCatalogDto>.Success(Map(biller, biller.Services.Where(x => x.IsActive)));
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerCatalogDto>> DisableBillerAsync(string code, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerCatalogDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        var biller = await repository.GetByCodeAsync(code, cancellationToken);
        if (biller is null)
        {
            return OperationResult<BillerCatalogDto>.Failure("biller_not_found", "Biller was not found.");
        }

        biller.Disable();
        await RecordAuditAsync(actorId, "BillerDisabled", biller.Code, reason, "IsActive: true -> false", cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return OperationResult<BillerCatalogDto>.Success(Map(biller, []));
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerServiceDto>> AddServiceAsync(string billerCode, AddBillerServiceRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerServiceDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        var biller = await repository.GetByCodeAsync(billerCode, cancellationToken);
        if (biller is null)
        {
            return OperationResult<BillerServiceDto>.Failure("biller_not_found", "Biller was not found.");
        }

        try
        {
            var fields = (request.RequiredFields ?? []).Select(ToDomainField).ToArray();
            var service = new BillerService(Guid.NewGuid(), request.Code, request.Name, request.Category, request.AmountMode, request.MinimumAmount, request.MaximumAmount, fields);
            biller.AddService(service);
            await RecordAuditAsync(actorId, "BillerServiceAdded", $"{biller.Code}/{service.Code}", reason, JsonSerializer.Serialize(Map(biller, service)), cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            return OperationResult<BillerServiceDto>.Success(Map(biller, service));
        }
        catch (ArgumentException exception)
        {
            return OperationResult<BillerServiceDto>.Failure("invalid_service", exception.Message);
        }
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerServiceDto>> UpdateServiceAsync(string billerCode, string serviceCode, UpdateBillerServiceRequest request, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerServiceDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        var biller = await repository.GetByCodeAsync(billerCode, cancellationToken);
        var service = biller?.Services.SingleOrDefault(x => x.Code.Equals(serviceCode, StringComparison.OrdinalIgnoreCase));
        if (service is null)
        {
            return OperationResult<BillerServiceDto>.Failure("service_not_found", "Service was not found.");
        }

        var before = Map(biller!, service);
        try
        {
            service.Update(request.Name, request.Category, request.AmountMode, request.MinimumAmount, request.MaximumAmount);
            if (request.RequiredFields is not null)
            {
                service.ReplaceRequiredFields(request.RequiredFields.Select(ToDomainField));
            }
        }
        catch (ArgumentException exception)
        {
            return OperationResult<BillerServiceDto>.Failure("invalid_service", exception.Message);
        }
        await RecordAuditAsync(actorId, "BillerServiceUpdated", $"{biller!.Code}/{service.Code}", reason, JsonSerializer.Serialize(new { Before = before, After = Map(biller, service) }), cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return OperationResult<BillerServiceDto>.Success(Map(biller, service));
    }

    /// <inheritdoc />
    public async Task<OperationResult<BillerServiceDto>> DisableServiceAsync(string billerCode, string serviceCode, Guid actorId, string reason, CancellationToken cancellationToken = default)
    {
        if (!CanAudit(actorId, reason, out var failure))
        {
            return OperationResult<BillerServiceDto>.Failure(failure!.Value.Code, failure.Value.Message);
        }

        var biller = await repository.GetByCodeAsync(billerCode, cancellationToken);
        var service = biller?.Services.SingleOrDefault(x => x.Code.Equals(serviceCode, StringComparison.OrdinalIgnoreCase));
        if (service is null)
        {
            return OperationResult<BillerServiceDto>.Failure("service_not_found", "Service was not found.");
        }

        service.Disable();
        await RecordAuditAsync(actorId, "BillerServiceDisabled", $"{biller!.Code}/{service.Code}", reason, "IsActive: true -> false", cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return OperationResult<BillerServiceDto>.Success(Map(biller, service));
    }

    private bool CanAudit(Guid actorId, string reason, out (string Code, string Message)? failure)
    {
        failure = null;
        if (actorId == Guid.Empty || string.IsNullOrWhiteSpace(reason))
        {
            failure = ("invalid_admin_action", "Authenticated administrator and change reason are required.");
        }
        else if (_auditSink is null)
        {
            failure = ("audit_unavailable", "Catalog changes are temporarily unavailable until the shared audit service is registered.");
        }

        return failure is null;
    }

    private Task RecordAuditAsync(Guid actorId, string action, string reference, string reason, string details, CancellationToken ct)
        => _auditSink!.RecordAdminActionAsync(actorId, action, reference, reason, details, timeProvider.GetUtcNow(), ct);

    private static IBillerCatalogAuditSink? SelectAuditSink(IEnumerable<IBillerCatalogAuditSink> sinks)
    {
        var all = sinks.ToArray();
        if (all.Length > 1)
        {
            throw new InvalidOperationException("Register exactly one shared catalog audit sink.");
        }

        return all.SingleOrDefault();
    }

    private static BillerCatalogDto Map(Biller biller, IEnumerable<BillerService> services)
        => new(biller.Id, biller.Code, biller.Name, services.Select(x => Map(biller, x)).ToArray(),
            biller.ProtocolType, biller.ResponseMode, biller.AdapterKey, biller.RequestTimeoutSeconds);

    private static BillerServiceDto Map(Biller biller, BillerService service)
        => new(service.Id, biller.Code, service.Code, service.Name, service.Category, service.AmountMode, service.MinimumAmount, service.MaximumAmount, service.IsActive,
            service.RequiredFields.OrderBy(x => x.SortOrder).Select(field => new BillerServiceFieldDto(field.Key, field.DisplayName, field.DataType, field.IsRequired, field.ValidationPattern, field.SortOrder)).ToArray(),
            biller.Id, biller.AdapterKey);

    private static BillerServiceField ToDomainField(BillerServiceFieldDto field)
        => new(Guid.NewGuid(), field.Key, field.DisplayName, field.DataType, field.IsRequired, field.ValidationPattern, field.SortOrder);
}
