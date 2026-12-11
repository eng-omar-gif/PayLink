using PayLink.Application.Catalog;
using PayLink.Application.Common;
using PayLink.Domain.Catalog;

namespace PayLink.UnitTests.Catalog;

public sealed class BillerCatalogServiceTests
{
    private readonly TestBillerCatalogRepository _repository = new();
    private readonly TestCatalogAuditSink _audit = new();
    private readonly Biller _electricity;
    private readonly BillerService _service;
    private readonly BillerCatalogService _catalog;

    public BillerCatalogServiceTests()
    {
        _service = new(Guid.NewGuid(), "ELECTRICITY", "Electricity", "Utility", "Fixed", 5m, 10000m,
            [new(Guid.NewGuid(), "meterNumber", "Meter number", "String", true, "^[0-9]{4,20}$")]);
        _electricity = new(Guid.NewGuid(), "ELECTROCO", "ElectroCo", "REST/JSON", "Immediate", "ElectroCo", 10);
        _electricity.AddService(_service);
        _repository.Add(_electricity);
        _repository.Add(new(Guid.NewGuid(), "AQUACO", "AquaCo", "SOAP/XML", "Immediate", "AquaCo", 10));
        _catalog = new(_repository, [_audit], TimeProvider.System);
    }

    [Fact]
    public async Task ListActiveAsync_HidesDisabledBillersAndServices()
    {
        _repository.Billers.Single(x => x.Code == "AQUACO").Disable();
        _service.Disable();

        var active = await _catalog.ListActiveAsync();

        Assert.Single(active);
        Assert.Equal("ELECTROCO", active[0].Code);
        Assert.Empty(active[0].Services);
    }

    [Fact]
    public async Task ValidateNewOperationAsync_MissingRequiredMeterFailsBeforeIntegration()
    {
        var result = await _catalog.ValidateNewOperationAsync("ELECTROCO", "ELECTRICITY", new Dictionary<string, string?>());

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_customer_inputs", result.ErrorCode);
        Assert.Equal("Missing required field: Meter number.", result.Error);
    }

    [Fact]
    public async Task DisableServiceAsync_AuditsAndBlocksNewOperation()
    {
        var result = await _catalog.DisableServiceAsync("ELECTROCO", "ELECTRICITY", Guid.NewGuid(), "Provider maintenance");
        var validation = await _catalog.ValidateNewOperationAsync("ELECTROCO", "ELECTRICITY", new Dictionary<string, string?> { ["meterNumber"] = "123456" });

        Assert.True(result.Succeeded);
        Assert.Single(_audit.Actions);
        Assert.Equal("BillerServiceDisabled", _audit.Actions[0].Action);
        Assert.Equal("service_disabled", validation.ErrorCode);
    }

    [Fact]
    public async Task CatalogMutation_FailsClosedWhenSharedAuditIsNotRegistered()
    {
        var catalogWithoutAudit = new BillerCatalogService(_repository, [], TimeProvider.System);

        var result = await catalogWithoutAudit.AddBillerAsync(new("TOPUPNET", "TopUpNet", "REST/JSON", "Callback", "TopUpNet", 10), Guid.NewGuid(), "Add provider");

        Assert.False(result.Succeeded);
        Assert.Equal("audit_unavailable", result.ErrorCode);
        Assert.DoesNotContain(_repository.Billers, x => x.Code == "TOPUPNET");
    }

    [Fact]
    public async Task AddBillerAsync_AddsAndAuditsNewBiller_AndRejectsDuplicateCode()
    {
        var request = new AddBillerRequest("FOURTH", "Fourth", "REST/JSON", "Immediate", "FOURTH", 10);

        var added = await _catalog.AddBillerAsync(request, Guid.NewGuid(), "Approved integration");
        var duplicate = await _catalog.AddBillerAsync(request, Guid.NewGuid(), "Duplicate attempt");

        Assert.True(added.Succeeded);
        Assert.Equal("FOURTH", added.Value!.Code);
        Assert.Equal("biller_code_exists", duplicate.ErrorCode);
        Assert.Contains(_audit.Actions, action => action.Action == "BillerAdded" && action.Reference == "FOURTH");
    }

    [Fact]
    public async Task UpdateAndDisableBillerAsync_AuditChangesAndBlockNewOperation()
    {
        var updated = await _catalog.UpdateBillerAsync("ELECTROCO", new("Electricity Provider", "REST/JSON", "Immediate", "ElectroCo", 8), Guid.NewGuid(), "Updated endpoint timing");
        var disabled = await _catalog.DisableBillerAsync("ELECTROCO", Guid.NewGuid(), "Provider maintenance");
        var validation = await _catalog.ValidateNewOperationAsync("ELECTROCO", "ELECTRICITY", new Dictionary<string, string?> { ["meterNumber"] = "123456" });

        Assert.True(updated.Succeeded);
        Assert.True(disabled.Succeeded);
        Assert.Equal("biller_disabled", validation.ErrorCode);
        Assert.Contains(_audit.Actions, action => action.Action == "BillerUpdated");
        Assert.Contains(_audit.Actions, action => action.Action == "BillerDisabled");
    }

    [Fact]
    public async Task AddUpdateAndDisableServiceAsync_AuditsCatalogEdits()
    {
        var newField = new BillerServiceFieldDto("accountNumber", "Account number", "String", true, "^[A-Z0-9]{4,20}$", 1);
        var added = await _catalog.AddServiceAsync("ELECTROCO", new("GAS", "Gas bill", "Utility", "BillAmount", 5m, 10000m, [newField]), Guid.NewGuid(), "Added gas billing");
        var updated = await _catalog.UpdateServiceAsync("ELECTROCO", "GAS", new("Gas service", "Utility", "BillAmount", 10m, 9000m, [newField]), Guid.NewGuid(), "Adjusted accepted range");
        var disabled = await _catalog.DisableServiceAsync("ELECTROCO", "GAS", Guid.NewGuid(), "Service suspended");

        Assert.True(added.Succeeded);
        Assert.Equal(10m, updated.Value!.MinimumAmount);
        Assert.True(disabled.Succeeded);
        Assert.Contains(_audit.Actions, action => action.Action == "BillerServiceAdded");
        Assert.Contains(_audit.Actions, action => action.Action == "BillerServiceUpdated");
        Assert.Contains(_audit.Actions, action => action.Action == "BillerServiceDisabled");
    }

    [Fact]
    public async Task AdminCatalogActions_ReturnClearValidationAndNotFoundFailures()
    {
        var invalidAdmin = await _catalog.DisableBillerAsync("ELECTROCO", Guid.Empty, "no actor");
        var invalidBiller = await _catalog.AddBillerAsync(new(" ", "bad", "REST", "Immediate", "ElectroCo", 10), Guid.NewGuid(), "bad config");
        var missingBiller = await _catalog.AddServiceAsync("NOT-FOUND", new("X", "X", "Utility", "BillAmount", 5m, 100m, []), Guid.NewGuid(), "test");
        var missingService = await _catalog.UpdateServiceAsync("ELECTROCO", "NOT-FOUND", new("X", "Utility", "BillAmount", 5m, 100m), Guid.NewGuid(), "test");
        var invalidRange = await _catalog.AddServiceAsync("ELECTROCO", new("BAD-RANGE", "Bad range", "Utility", "BillAmount", 100m, 50m, []), Guid.NewGuid(), "test");

        Assert.Equal("invalid_admin_action", invalidAdmin.ErrorCode);
        Assert.Equal("invalid_biller", invalidBiller.ErrorCode);
        Assert.Equal("biller_not_found", missingBiller.ErrorCode);
        Assert.Equal("service_not_found", missingService.ErrorCode);
        Assert.Equal("invalid_service", invalidRange.ErrorCode);
    }
}

internal sealed class TestBillerCatalogRepository : IBillerCatalogRepository
{
    public List<Biller> Billers { get; } = [];
    public Task<IReadOnlyList<Biller>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Biller>>(Billers.ToArray());
    public Task<Biller?> GetByCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(Billers.SingleOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase)));
    public void Add(Biller biller) => Billers.Add(biller);
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class TestCatalogAuditSink : IBillerCatalogAuditSink
{
    public List<(string Action, string Reference, string Reason)> Actions { get; } = [];
    public Task RecordAdminActionAsync(Guid actorId, string action, string subjectReference, string reason, string changeDetails, DateTimeOffset occurredAt, CancellationToken cancellationToken)
    {
        Actions.Add((action, subjectReference, reason));
        return Task.CompletedTask;
    }
}
