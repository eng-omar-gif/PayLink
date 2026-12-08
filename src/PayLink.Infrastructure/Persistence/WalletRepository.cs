using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.Infrastructure.Persistence;

public sealed class WalletRepository(PayLinkDbContext db) : IAccountRepository, IWalletRepository, ILedgerRepository, IFundHoldRepository, IAgentFundingAuthorizer, IWalletUnitOfWork
{
    public Task<Customer?> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken) => db.Customers.SingleOrDefaultAsync(x => x.Id == customerId, cancellationToken);
    public Task<Customer?> GetByContactAsync(string normalizedContact, CancellationToken cancellationToken) => db.Customers.SingleOrDefaultAsync(x => x.ContactIdentifier == normalizedContact.Trim().ToUpperInvariant(), cancellationToken);
    public void AddCustomer(Customer customer) => db.Customers.Add(customer);
    public Task<WalletEntity?> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken) => db.Wallets.SingleOrDefaultAsync(x => x.CustomerId == customerId, cancellationToken);
    public Task<WalletEntity?> GetByIdAsync(Guid walletId, CancellationToken cancellationToken) => db.Wallets.SingleOrDefaultAsync(x => x.Id == walletId, cancellationToken);
    public void AddWallet(WalletEntity wallet) => db.Wallets.Add(wallet);
    public void MarkFinancialChange(WalletEntity wallet) => wallet.AdvanceRevision();
    public async Task<(decimal Available, decimal Held)> GetBalancesAsync(Guid walletId, CancellationToken cancellationToken)
    {
        var totals = await db.LedgerEntries.AsNoTracking().Where(x => x.WalletId == walletId)
            .GroupBy(_ => 1).Select(g => new { Available = g.Sum(x => x.AvailableDelta), Held = g.Sum(x => x.HeldDelta) })
            .SingleOrDefaultAsync(cancellationToken);
        return (totals?.Available ?? 0m, totals?.Held ?? 0m);
    }
    public async Task<IReadOnlyList<LedgerEntry>> GetHistoryAsync(Guid walletId, int skip, int take, CancellationToken cancellationToken)
        => await db.LedgerEntries.AsNoTracking().Where(x => x.WalletId == walletId).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
    public Task<bool> ReferenceExistsAsync(string reference, CancellationToken cancellationToken) => db.LedgerEntries.AnyAsync(x => x.Reference == reference, cancellationToken);
    public Task<LedgerEntry?> GetByReferenceAsync(string reference, CancellationToken cancellationToken) => db.LedgerEntries.AsNoTracking().Where(x => x.Reference == reference).OrderBy(x => x.Type).FirstOrDefaultAsync(cancellationToken);
    public void AddEntry(LedgerEntry entry) => db.LedgerEntries.Add(entry);
    public Task<FundHold?> GetByPaymentReferenceAsync(string paymentReference, CancellationToken cancellationToken) => db.FundHolds.SingleOrDefaultAsync(x => x.PaymentReference == paymentReference, cancellationToken);
    public void AddHold(FundHold hold) => db.FundHolds.Add(hold);

    public Task<bool> IsAuthorizedAsync(Guid agentId, Guid customerId, string consentReference, CancellationToken cancellationToken)
        => db.AgentFundingConsents.AsNoTracking().AnyAsync(x => x.AgentId == agentId && x.CustomerId == customerId && x.Reference == consentReference && x.RevokedAt == null, cancellationToken);

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException ex) { await transaction.RollbackAsync(cancellationToken); db.ChangeTracker.Clear(); throw new WalletConcurrencyException(ex); }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex)) { await transaction.RollbackAsync(cancellationToken); db.ChangeTracker.Clear(); throw new PersistenceConflictException(ex); }
        catch (DbUpdateException ex) when (IsSerializationFailure(ex)) { await transaction.RollbackAsync(cancellationToken); db.ChangeTracker.Clear(); throw new WalletConcurrencyException(ex); }
        catch (SqlException ex) when (ex.Number is 1205 or 3960) { await transaction.RollbackAsync(cancellationToken); db.ChangeTracker.Clear(); throw new WalletConcurrencyException(ex); }
        catch { await transaction.RollbackAsync(cancellationToken); db.ChangeTracker.Clear(); throw; }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException ex) { throw new WalletConcurrencyException(ex); }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex)) { throw new PersistenceConflictException(ex); }
        catch (DbUpdateException ex) when (IsSerializationFailure(ex)) { throw new WalletConcurrencyException(ex); }
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: 2601 or 2627 };
    private static bool IsSerializationFailure(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: 1205 or 3960 };
}
