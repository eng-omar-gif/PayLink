using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.Application.Persistence;

public interface IAccountRepository
{
    Task<Customer?> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken);
    Task<Customer?> GetByContactAsync(string normalizedContact, CancellationToken cancellationToken);
    Task<IReadOnlyList<Customer>> ListBasicCustomersAsync(CancellationToken cancellationToken);
    void AddCustomer(Customer customer);
}

public interface IWalletRepository
{
    Task<WalletEntity?> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken);
    Task<WalletEntity?> GetByIdAsync(Guid walletId, CancellationToken cancellationToken);
    void AddWallet(WalletEntity wallet);
    void MarkFinancialChange(WalletEntity wallet);
}

public interface ILedgerRepository
{
    Task<(decimal Available, decimal Held)> GetBalancesAsync(Guid walletId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LedgerEntry>> GetHistoryAsync(Guid walletId, int skip, int take, CancellationToken cancellationToken);
    Task<LedgerEntry?> GetByReferenceAsync(string reference, CancellationToken cancellationToken);
    Task<IReadOnlyList<LedgerEntry>> GetTransferEntriesByReferenceAsync(string reference, CancellationToken cancellationToken);
    Task<bool> ReferenceExistsAsync(string reference, CancellationToken cancellationToken);
    void AddEntry(LedgerEntry entry);
}

public interface IFundHoldRepository
{
    Task<FundHold?> GetByPaymentReferenceAsync(string paymentReference, CancellationToken cancellationToken);
    void AddHold(FundHold hold);
}

public interface IAgentFundingAuthorizer
{
    Task<bool> IsAuthorizedAsync(Guid agentId, Guid customerId, string consentReference, CancellationToken cancellationToken);
    Task GrantAsync(Guid agentId, Guid customerId, string consentReference, DateTimeOffset grantedAt, CancellationToken cancellationToken);
}

/// <summary>Runs a callback and all tracked changes in one relational transaction.</summary>
public interface IWalletUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class WalletConcurrencyException : Exception
{
    public WalletConcurrencyException(Exception innerException) : base("Wallet changed concurrently; retry the operation.", innerException) { }
}

public sealed class PersistenceConflictException : Exception
{
    public PersistenceConflictException(Exception innerException) : base("A unique financial reference already exists.", innerException) { }
}

public sealed class PaymentConcurrencyException : Exception
{
    public PaymentConcurrencyException(Exception innerException, IReadOnlyList<string> conflictingEntities)
        : base($"Payment confirmation encountered a concurrency conflict ({string.Join(", ", conflictingEntities)}).", innerException)
        => ConflictingEntities = conflictingEntities;

    public IReadOnlyList<string> ConflictingEntities { get; }
}
