using PayLink.Application.Common;
using PayLink.Domain.Accounts;

namespace PayLink.Application.Accounts;

public sealed record RegisterCustomerRequest(string ContactIdentifier, string DisplayName);
public sealed record CustomerAccountDto(Guid CustomerId, string ContactIdentifier, string DisplayName,
    VerificationLevel VerificationLevel, decimal DailyPaymentLimit, Guid WalletId, DateTimeOffset CreatedAt);
public sealed record VerificationApproval(Guid ApprovedByAdministratorId);

public interface IDailyPaymentLimitPolicy
{
    decimal GetLimit(VerificationLevel level);
}

public interface IAccountService
{
    Task<OperationResult<CustomerAccountDto>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerAccountDto?> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<OperationResult<CustomerAccountDto>> ApproveVerificationAsync(Guid customerId, VerificationApproval approval, CancellationToken cancellationToken = default);
}
