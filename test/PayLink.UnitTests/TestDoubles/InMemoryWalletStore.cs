using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.UnitTests.TestDoubles;

internal sealed class InMemoryWalletStore : IAccountRepository, IWalletRepository, ILedgerRepository, IFundHoldRepository, IAgentFundingAuthorizer, IWalletUnitOfWork
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<Guid, Customer> _customers = [];
    private readonly Dictionary<Guid, WalletEntity> _wallets = [];
    private readonly List<LedgerEntry> _entries = [];
    private readonly Dictionary<string, FundHold> _holds = new(StringComparer.Ordinal);
    private readonly List<Customer> _pendingCustomers = [];
    private readonly List<WalletEntity> _pendingWallets = [];
    private readonly List<LedgerEntry> _pendingEntries = [];
    private readonly List<FundHold> _pendingHolds = [];

    public Task<Customer?> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken) => Task.FromResult(_customers.GetValueOrDefault(customerId));
    public Task<Customer?> GetByContactAsync(string normalizedContact, CancellationToken cancellationToken) => Task.FromResult(_customers.Values.SingleOrDefault(x => x.ContactIdentifier == normalizedContact));
    public Task<IReadOnlyList<Customer>> ListBasicCustomersAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Customer>>(_customers.Values.Where(x => x.VerificationLevel == VerificationLevel.Basic).ToArray());
    public void AddCustomer(Customer customer) => _pendingCustomers.Add(customer);
    public Task<WalletEntity?> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken) => Task.FromResult(_wallets.Values.SingleOrDefault(x => x.CustomerId == customerId));
    public Task<WalletEntity?> GetByIdAsync(Guid walletId, CancellationToken cancellationToken) => Task.FromResult(_wallets.GetValueOrDefault(walletId));
    public void AddWallet(WalletEntity wallet) => _pendingWallets.Add(wallet);
    public void MarkFinancialChange(WalletEntity wallet) => wallet.AdvanceRevision();
    public Task<(decimal Available, decimal Held)> GetBalancesAsync(Guid walletId, CancellationToken cancellationToken)
        => Task.FromResult((_entries.Where(x => x.WalletId == walletId).Sum(x => x.AvailableDelta), _entries.Where(x => x.WalletId == walletId).Sum(x => x.HeldDelta)));
    public Task<IReadOnlyList<LedgerEntry>> GetHistoryAsync(Guid walletId, int skip, int take, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<LedgerEntry>>(_entries.Where(x => x.WalletId == walletId).OrderByDescending(x => x.CreatedAt).Skip(skip).Take(take).ToArray());
    public Task<bool> ReferenceExistsAsync(string reference, CancellationToken cancellationToken) => Task.FromResult(_entries.Any(x => x.Reference == reference));
    public Task<LedgerEntry?> GetByReferenceAsync(string reference, CancellationToken cancellationToken) => Task.FromResult(_entries.SingleOrDefault(x => x.Reference == reference));
    public Task<IReadOnlyList<LedgerEntry>> GetTransferEntriesByReferenceAsync(string reference, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<LedgerEntry>>(_entries.Where(x => x.Reference == reference
            && x.Type is LedgerEntryType.TransferDebit or LedgerEntryType.TransferCredit).ToArray());
    public void AddEntry(LedgerEntry entry) => _pendingEntries.Add(entry);
    public Task<FundHold?> GetByPaymentReferenceAsync(string paymentReference, CancellationToken cancellationToken) => Task.FromResult(_holds.GetValueOrDefault(paymentReference));
    public void AddHold(FundHold hold) => _pendingHolds.Add(hold);
    public Task<bool> IsAuthorizedAsync(Guid agentId, Guid customerId, string consentReference, CancellationToken cancellationToken) => Task.FromResult(true);
    public Task GrantAsync(Guid agentId, Guid customerId, string consentReference, DateTimeOffset grantedAt, CancellationToken cancellationToken)
        => Task.CompletedTask;

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return await operation(cancellationToken); }
        finally { _gate.Release(); }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var c in _pendingCustomers) _customers.Add(c.Id, c);
        foreach (var w in _pendingWallets) _wallets.Add(w.Id, w);
        foreach (var e in _pendingEntries) _entries.Add(e);
        foreach (var h in _pendingHolds) _holds.Add(h.PaymentReference, h);
        _pendingCustomers.Clear(); _pendingWallets.Clear(); _pendingEntries.Clear(); _pendingHolds.Clear();
        return Task.CompletedTask;
    }
}
