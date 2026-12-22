using PayLink.Application.Common;
using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using Microsoft.AspNetCore.Identity;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.Application.Accounts;

public sealed class AccountService(IAccountRepository accounts, IWalletRepository wallets, IWalletUnitOfWork unitOfWork,
    IDailyPaymentLimitPolicy dailyLimitPolicy, TimeProvider timeProvider, IPasswordHasher<Customer>? passwordHasher = null) : IAccountService
{
    public async Task<OperationResult<CustomerAccountDto>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return OperationResult<CustomerAccountDto>.Failure("invalid_request", "Registration details are required.");
        }

        if (!string.IsNullOrEmpty(request.Password) && !IsStrongPassword(request.Password))
        {
            return OperationResult<CustomerAccountDto>.Failure("weak_password", "Password must be at least 8 characters and contain a letter and a number.");
        }

        Customer customer;
        try
        {
            customer = new Customer(Guid.NewGuid(), request.ContactIdentifier, request.DisplayName, timeProvider.GetUtcNow());
            customer.SetContactDetails(request.EmailAddress, request.PhoneNumber);
        }
        catch (ArgumentException ex)
        {
            return OperationResult<CustomerAccountDto>.Failure("invalid_registration", ex.Message);
        }

        if (!string.IsNullOrEmpty(request.Password))
        {
            customer.SetPasswordHash((passwordHasher ?? new PasswordHasher<Customer>()).HashPassword(customer, request.Password));
        }

        if (await accounts.GetByContactAsync(customer.ContactIdentifier, cancellationToken) is not null)
        {
            return OperationResult<CustomerAccountDto>.Failure("duplicate_customer", "An account with this contact already exists.");
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var wallet = new WalletEntity(Guid.NewGuid(), customer.Id, customer.CreatedAt);
            try
            {
                // Persisting the account and its wallet together prevents an account without a wallet.
                await unitOfWork.ExecuteAsync(async ct =>
                {
                    accounts.AddCustomer(customer);
                    wallets.AddWallet(wallet);
                    await unitOfWork.SaveChangesAsync(ct);
                    return true;
                }, cancellationToken);
                return OperationResult<CustomerAccountDto>.Success(Map(customer, wallet.PublicIdentifier));
            }
            catch (PersistenceConflictException)
            {
                if (await accounts.GetByContactAsync(customer.ContactIdentifier, cancellationToken) is not null)
                {
                    return OperationResult<CustomerAccountDto>.Failure("duplicate_customer", "An account with this contact already exists.");
                }
            }
        }
        return OperationResult<CustomerAccountDto>.Failure("wallet_identifier_unavailable", "A unique wallet identifier could not be generated. Please retry registration.");
    }

    public async Task<CustomerAccountDto?> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = await accounts.GetCustomerAsync(customerId, cancellationToken);
        var wallet = customer is null ? null : await wallets.GetByCustomerAsync(customerId, cancellationToken);
        return customer is null || wallet is null ? null : Map(customer, wallet.PublicIdentifier);
    }

    public async Task<IReadOnlyList<CustomerAccountDto>> ListBasicCustomersAsync(CancellationToken cancellationToken = default)
    {
        var customers = await accounts.ListBasicCustomersAsync(cancellationToken);
        return customers.Select(customer => Map(customer, customer.Wallet?.PublicIdentifier ?? string.Empty)).ToArray();
    }

    public async Task<OperationResult<CustomerAccountDto>> UpdateProfileAsync(Guid customerId, UpdateCustomerProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return OperationResult<CustomerAccountDto>.Failure("invalid_request", "Profile details are required.");
        }

        Customer? customer = null;
        try
        {
            await unitOfWork.ExecuteAsync(async ct =>
            {
                customer = await accounts.GetCustomerAsync(customerId, ct);
                if (customer is not null)
                {
                    customer.UpdateProfile(request.DisplayName, request.EmailAddress, request.PhoneNumber);
                }

                await unitOfWork.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return OperationResult<CustomerAccountDto>.Failure("invalid_profile", ex.Message);
        }
        if (customer is null)
        {
            return OperationResult<CustomerAccountDto>.Failure("not_found", "Customer was not found.");
        }

        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        return wallet is null
            ? OperationResult<CustomerAccountDto>.Failure("wallet_missing", "Customer wallet was not found.")
            : OperationResult<CustomerAccountDto>.Success(Map(customer, wallet.PublicIdentifier));
    }

    public async Task<OperationResult<bool>> ChangePasswordAsync(Guid customerId, ChangeCustomerPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return OperationResult<bool>.Failure("current_password_required", "Enter your current password.");
        }

        if (!IsStrongPassword(request.NewPassword))
        {
            return OperationResult<bool>.Failure("weak_password", "New password must be at least 8 characters and contain a letter and a number.");
        }

        try
        {
            var result = await unitOfWork.ExecuteAsync(async ct =>
            {
                var customer = await accounts.GetCustomerAsync(customerId, ct);
                if (customer?.PasswordHash is null)
                {
                    return OperationResult<bool>.Failure("account_not_found", "Account credentials were not found.");
                }

                if ((passwordHasher ?? new PasswordHasher<Customer>()).VerifyHashedPassword(customer, customer.PasswordHash, request.CurrentPassword)
                    == PasswordVerificationResult.Failed)
                {
                    return OperationResult<bool>.Failure("invalid_current_password", "Current password is incorrect.");
                }

                customer.ChangePasswordHash((passwordHasher ?? new PasswordHasher<Customer>()).HashPassword(customer, request.NewPassword));
                await unitOfWork.SaveChangesAsync(ct);
                return OperationResult<bool>.Success(true);
            }, cancellationToken);
            return result;
        }
        catch (PersistenceConflictException)
        {
            return OperationResult<bool>.Failure("password_update_conflict", "Password could not be updated. Please try again.");
        }
    }

    public async Task<OperationResult<CustomerAccountDto>> ApproveVerificationAsync(Guid customerId, VerificationApproval approval, CancellationToken cancellationToken = default)
    {
        if (approval is null || approval.ApprovedByAdministratorId == Guid.Empty)
        {
            return OperationResult<CustomerAccountDto>.Failure("approval_required", "An authenticated administrator approval is required.");
        }

        Customer? customer = null;
        try
        {
            await unitOfWork.ExecuteAsync(async ct =>
            {
                customer = await accounts.GetCustomerAsync(customerId, ct);
                if (customer is not null)
                {
                    customer.UpgradeToVerified(approval.ApprovedByAdministratorId, timeProvider.GetUtcNow());
                }

                await unitOfWork.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return OperationResult<CustomerAccountDto>.Failure("invalid_transition", ex.Message);
        }
        if (customer is null)
        {
            return OperationResult<CustomerAccountDto>.Failure("not_found", "Customer was not found.");
        }

        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        if (wallet is null)
        {
            return OperationResult<CustomerAccountDto>.Failure("wallet_missing", "Customer wallet was not found.");
        }

        return OperationResult<CustomerAccountDto>.Success(Map(customer, wallet.PublicIdentifier));
    }

    public async Task<OperationResult<bool>> SetStatusAsync(Guid customerId, AccountStatus status, CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty || status is not (AccountStatus.Active or AccountStatus.Disabled))
        {
            return OperationResult<bool>.Failure("invalid_request", "A valid customer and account status are required.");
        }

        return await unitOfWork.ExecuteAsync(async ct =>
        {
            var customer = await accounts.GetCustomerAsync(customerId, ct);
            if (customer is null)
            {
                return OperationResult<bool>.Failure("not_found", "Customer was not found.");
            }

            customer.SetStatus(status);
            await unitOfWork.SaveChangesAsync(ct);
            return OperationResult<bool>.Success(true);
        }, cancellationToken);
    }

    public async Task<OperationResult<bool>> SetAgentStatusAsync(Guid customerId, bool isAgent, CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty) return OperationResult<bool>.Failure("invalid_request", "A valid customer is required.");
        return await unitOfWork.ExecuteAsync(async ct =>
        {
            var customer = await accounts.GetCustomerAsync(customerId, ct);
            if (customer is null) return OperationResult<bool>.Failure("not_found", "Customer was not found.");
            try
            {
                customer.SetAgentStatus(isAgent);
            }
            catch (InvalidOperationException exception)
            {
                return OperationResult<bool>.Failure("invalid_agent_status", exception.Message);
            }
            await unitOfWork.SaveChangesAsync(ct);
            return OperationResult<bool>.Success(true);
        }, cancellationToken);
    }

    private CustomerAccountDto Map(Customer c, string walletIdentifier) => new(c.Id, c.ContactIdentifier, c.DisplayName,
        c.VerificationLevel, dailyLimitPolicy.GetLimit(c.VerificationLevel), walletIdentifier, c.CreatedAt,
        c.EmailAddress, c.PhoneNumber);

    private static bool IsStrongPassword(string password)
        => password.Length >= 8 && password.Any(char.IsLetter) && password.Any(char.IsDigit);
}
