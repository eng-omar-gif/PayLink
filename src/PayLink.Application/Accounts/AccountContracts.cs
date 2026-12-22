using PayLink.Application.Common;
using PayLink.Domain.Accounts;

namespace PayLink.Application.Accounts;

public sealed record RegisterCustomerRequest(string ContactIdentifier, string DisplayName, string Password = "",
    string? EmailAddress = null, string? PhoneNumber = null);
public sealed record CustomerAccountDto(Guid CustomerId, string ContactIdentifier, string DisplayName,
    VerificationLevel VerificationLevel, decimal DailyPaymentLimit, string WalletIdentifier, DateTimeOffset CreatedAt,
    string? EmailAddress = null, string? PhoneNumber = null);
public sealed record VerificationApproval(Guid ApprovedByAdministratorId);
public sealed record UpdateCustomerProfileRequest(string DisplayName, string? EmailAddress, string? PhoneNumber);
public sealed record ChangeCustomerPasswordRequest(string CurrentPassword, string NewPassword);

public interface IDailyPaymentLimitPolicy
{
    decimal GetLimit(VerificationLevel level);
}

public interface IAccountService
{
    Task<OperationResult<CustomerAccountDto>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerAccountDto?> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerAccountDto>> ListBasicCustomersAsync(CancellationToken cancellationToken = default);
    Task<OperationResult<CustomerAccountDto>> UpdateProfileAsync(Guid customerId, UpdateCustomerProfileRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> ChangePasswordAsync(Guid customerId, ChangeCustomerPasswordRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<CustomerAccountDto>> ApproveVerificationAsync(Guid customerId, VerificationApproval approval, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> SetStatusAsync(Guid customerId, AccountStatus status, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> SetAgentStatusAsync(Guid customerId, bool isAgent, CancellationToken cancellationToken = default);
}
