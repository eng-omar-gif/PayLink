using PayLink.Application.Common;
using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.Application.Accounts;

public sealed class AccountService(IAccountRepository accounts, IWalletRepository wallets, IWalletUnitOfWork unitOfWork,
    IDailyPaymentLimitPolicy dailyLimitPolicy, TimeProvider timeProvider) : IAccountService
{
    public async Task<OperationResult<CustomerAccountDto>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) return OperationResult<CustomerAccountDto>.Failure("invalid_request", "Registration details are required.");
        Customer customer;
        try { customer = new Customer(Guid.NewGuid(), request.ContactIdentifier, request.DisplayName, timeProvider.GetUtcNow()); }
        catch (ArgumentException ex) { return OperationResult<CustomerAccountDto>.Failure("invalid_registration", ex.Message); }

        if (await accounts.GetByContactAsync(customer.ContactIdentifier, cancellationToken) is not null)
            return OperationResult<CustomerAccountDto>.Failure("duplicate_customer", "An account with this contact already exists.");

        var wallet = new WalletEntity(Guid.NewGuid(), customer.Id, customer.CreatedAt);
        try
        {
            await unitOfWork.ExecuteAsync(async ct =>
            {
                accounts.AddCustomer(customer);
                wallets.AddWallet(wallet);
                await unitOfWork.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            return OperationResult<CustomerAccountDto>.Failure("duplicate_customer", "An account with this contact already exists.");
        }
        return OperationResult<CustomerAccountDto>.Success(Map(customer, wallet.Id));
    }

    public async Task<CustomerAccountDto?> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = await accounts.GetCustomerAsync(customerId, cancellationToken);
        var wallet = customer is null ? null : await wallets.GetByCustomerAsync(customerId, cancellationToken);
        return customer is null || wallet is null ? null : Map(customer, wallet.Id);
    }

    public async Task<OperationResult<CustomerAccountDto>> ApproveVerificationAsync(Guid customerId, VerificationApproval approval, CancellationToken cancellationToken = default)
    {
        if (approval is null || approval.ApprovedByAdministratorId == Guid.Empty)
            return OperationResult<CustomerAccountDto>.Failure("approval_required", "An authenticated administrator approval is required.");
        Customer? customer = null;
        try
        {
            await unitOfWork.ExecuteAsync(async ct =>
            {
                customer = await accounts.GetCustomerAsync(customerId, ct);
                if (customer is not null) customer.UpgradeToVerified(approval.ApprovedByAdministratorId, timeProvider.GetUtcNow());
                await unitOfWork.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (InvalidOperationException ex) { return OperationResult<CustomerAccountDto>.Failure("invalid_transition", ex.Message); }
        if (customer is null) return OperationResult<CustomerAccountDto>.Failure("not_found", "Customer was not found.");
        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        if (wallet is null) return OperationResult<CustomerAccountDto>.Failure("wallet_missing", "Customer wallet was not found.");
        return OperationResult<CustomerAccountDto>.Success(Map(customer, wallet.Id));
    }

    private CustomerAccountDto Map(Customer c, Guid walletId) => new(c.Id, c.ContactIdentifier, c.DisplayName,
        c.VerificationLevel, dailyLimitPolicy.GetLimit(c.VerificationLevel), walletId, c.CreatedAt);
}
