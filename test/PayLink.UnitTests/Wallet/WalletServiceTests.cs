using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Domain.Wallet;
using PayLink.UnitTests.TestDoubles;

namespace PayLink.UnitTests.Wallet;

public sealed class WalletServiceTests
{
    private readonly InMemoryWalletStore _store = new();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly WalletService _service;

    public WalletServiceTests()
    {
        _service = new(_store, _store, _store, _store, _store, _store, TimeProvider.System);
        var customer = new PayLink.Domain.Accounts.Customer(_customerId, "wallet@example.com", "Wallet", DateTimeOffset.UtcNow);
        var wallet = new PayLink.Domain.Wallet.Wallet(Guid.NewGuid(), _customerId, DateTimeOffset.UtcNow);
        _store.AddCustomer(customer); _store.AddWallet(wallet);
        _store.ExecuteAsync(async ct => { await _store.SaveChangesAsync(ct); return true; }, default).GetAwaiter().GetResult();
    }

    private Task<PayLink.Application.Common.OperationResult<PayLink.Application.Wallet.LedgerEntryDto>> Fund(decimal amount = 100m, string reference = "fund-1")
        => _service.FundSimulatedCardAsync(new(_customerId, amount, reference, _actorId));

    [Fact]
    public async Task NewWallet_HasZeroBalances() => Assert.Equal(0m, (await _service.GetWalletBalanceAsync(_customerId))!.TotalBalance);

    [Fact]
    public async Task Funding_CreditsLedgerAndDuplicateReferenceIsIdempotent()
    {
        Assert.True((await Fund()).Succeeded);
        Assert.True((await Fund()).Succeeded);
        var balance = await _service.GetWalletBalanceAsync(_customerId);
        Assert.Equal(100m, balance!.AvailableBalance);
        Assert.Single((await _service.GetTransactionHistoryAsync(_customerId))!.Entries);
    }

    [Fact]
    public async Task UnconfirmedFunding_DoesNotCredit()
    {
        var result = await _service.FundSimulatedCardAsync(new(_customerId, 50m, "unconfirmed", _actorId, false));
        Assert.Equal("funding_not_confirmed", result.ErrorCode);
        Assert.Equal(0m, (await _service.GetAvailableBalanceAsync(_customerId)));
    }

    [Fact]
    public async Task Funding_RejectsNonPositiveOrExcessPrecision()
    {
        Assert.False((await Fund(0m, "zero")).Succeeded);
        Assert.False((await Fund(10.001m, "fraction")).Succeeded);
    }

    [Fact]
    public async Task Hold_ReservesFundsAndCaptureConsumesExactlyOnce()
    {
        await Fund();
        var placed = await _service.PlaceHoldAsync(new(_customerId, "payment-1", 70m, _actorId));
        Assert.True(placed.Succeeded);
        Assert.Equal(30m, (await _service.GetAvailableBalanceAsync(_customerId)));
        Assert.Equal(70m, (await _service.GetHeldBalanceAsync(_customerId)));
        Assert.True((await _service.CaptureHoldAsync(_customerId, "payment-1", _actorId)).Succeeded);
        Assert.True((await _service.CaptureHoldAsync(_customerId, "payment-1", _actorId)).Succeeded);
        var balance = await _service.GetWalletBalanceAsync(_customerId);
        Assert.Equal(30m, balance!.TotalBalance);
        Assert.Equal(0m, balance.HeldBalance);
    }

    [Fact]
    public async Task Hold_RejectsInsufficientFundsAndDuplicateReferenceWithDifferentAmount()
    {
        await Fund();
        Assert.Equal("insufficient_funds", (await _service.PlaceHoldAsync(new(_customerId, "payment-1", 101m, _actorId))).ErrorCode);
        Assert.True((await _service.PlaceHoldAsync(new(_customerId, "payment-1", 60m, _actorId))).Succeeded);
        Assert.Equal("reference_conflict", (await _service.PlaceHoldAsync(new(_customerId, "payment-1", 50m, _actorId))).ErrorCode);
    }

    [Fact]
    public async Task Hold_ReleaseReturnsFundsOnceAndCannotThenCapture()
    {
        await Fund();
        await _service.PlaceHoldAsync(new(_customerId, "payment-1", 45m, _actorId));
        Assert.True((await _service.ReleaseHoldAsync(_customerId, "payment-1", _actorId)).Succeeded);
        Assert.True((await _service.ReleaseHoldAsync(_customerId, "payment-1", _actorId)).Succeeded);
        Assert.Equal(100m, (await _service.GetAvailableBalanceAsync(_customerId)));
        Assert.Equal("invalid_hold_state", (await _service.CaptureHoldAsync(_customerId, "payment-1", _actorId)).ErrorCode);
    }

    [Fact]
    public async Task CaptureCannotBeReleased()
    {
        await Fund(); await _service.PlaceHoldAsync(new(_customerId, "payment-1", 45m, _actorId));
        await _service.CaptureHoldAsync(_customerId, "payment-1", _actorId);
        Assert.Equal("invalid_hold_state", (await _service.ReleaseHoldAsync(_customerId, "payment-1", _actorId)).ErrorCode);
    }

    [Fact]
    public async Task DuplicateFundingWithDifferentAmountIsConflict()
    {
        await Fund(25m);
        Assert.Equal("reference_conflict", (await Fund(26m)).ErrorCode);
        Assert.Equal(25m, await _service.GetAvailableBalanceAsync(_customerId));
    }

    [Fact]
    public async Task ConcurrentHolds_CannotOverspend()
    {
        await Fund(100m);
        var a = _service.PlaceHoldAsync(new(_customerId, "payment-a", 70m, _actorId));
        var b = _service.PlaceHoldAsync(new(_customerId, "payment-b", 60m, _actorId));
        var results = await Task.WhenAll(a, b);
        Assert.Single(results, x => x.Succeeded);
        Assert.Single(results, x => x.ErrorCode == "insufficient_funds");
        var balance = await _service.GetWalletBalanceAsync(_customerId);
        Assert.True(balance!.AvailableBalance >= 0m);
        Assert.Equal(100m, balance.AvailableBalance + balance.HeldBalance);
    }

    [Fact]
    public async Task ConcurrentFundingWithDistinctReferences_RecordsBothCredits()
    {
        var results = await Task.WhenAll(Fund(40m, "fund-a"), Fund(60m, "fund-b"));
        Assert.All(results, result => Assert.True(result.Succeeded));
        Assert.Equal(100m, await _service.GetAvailableBalanceAsync(_customerId));
        Assert.Equal(2, (await _service.GetTransactionHistoryAsync(_customerId))!.Entries.Count);
    }

    [Fact]
    public async Task UnknownPaymentCanRemainHeldUntilPaymentModuleResolvesIt()
    {
        await Fund(); await _service.PlaceHoldAsync(new(_customerId, "payment-unknown", 90m, _actorId));
        var balance = await _service.GetWalletBalanceAsync(_customerId);
        Assert.Equal(90m, balance!.HeldBalance);
        Assert.Equal(10m, balance.AvailableBalance);
    }
}
