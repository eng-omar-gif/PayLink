using PayLink.Application.Common;
using PayLink.Domain.Wallet;

namespace PayLink.Application.Wallet;

public sealed record WalletBalanceDto(string WalletIdentifier, Guid CustomerId, string Currency, decimal TotalBalance,
    decimal AvailableBalance, decimal HeldBalance);
public sealed record LedgerEntryDto(Guid EntryId, LedgerEntryType Type, string Reference, decimal AvailableDelta,
    decimal HeldDelta, string Description, DateTimeOffset CreatedAt);
public sealed record TransactionHistoryDto(IReadOnlyList<LedgerEntryDto> Entries, int Page, int PageSize, bool HasMore);
public sealed record FundingRequest(Guid CustomerId, decimal Amount, string Reference, Guid ActorId, bool Confirmed = true);
public sealed record AgentCashFundingRequest(Guid CustomerId, Guid AgentId, decimal Amount, string Reference, string ConsentReference);
public sealed record HoldRequest(Guid CustomerId, string PaymentReference, decimal Amount, Guid ActorId);
public sealed record HoldOperationDto(Guid HoldId, Guid WalletId, string PaymentReference, decimal Amount, HoldStatus Status);
public sealed record WalletTransferRequest(Guid SenderCustomerId, string RecipientContactIdentifier, decimal Amount, string Reference, Guid ActorId, string? Note = null);
public sealed record WalletTransferDto(string Reference, Guid RecipientCustomerId, string RecipientDisplayName, decimal Amount, DateTimeOffset CreatedAt);

/// <summary>Stable payment-module contract. Unknown payment outcomes must leave their hold active.</summary>
public interface IWalletService
{
    Task<WalletBalanceDto?> GetWalletBalanceAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<decimal?> GetAvailableBalanceAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<decimal?> GetHeldBalanceAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<TransactionHistoryDto?> GetTransactionHistoryAsync(Guid customerId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default);
    Task<OperationResult<LedgerEntryDto>> FundSimulatedCardAsync(FundingRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<LedgerEntryDto>> FundAgentCashAsync(AgentCashFundingRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<LedgerEntryDto>> CreditRefundAsync(Guid customerId, decimal amount, string reference, Guid actorId, CancellationToken cancellationToken = default);
    Task<OperationResult<LedgerEntryDto>> CreditAgentCommissionAsync(Guid agentCustomerId, decimal amount, string reference, Guid actorId, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> GrantAgentPaymentConsentAsync(Guid customerId, Guid agentCustomerId, string consentReference, CancellationToken cancellationToken = default);
    Task<OperationResult<WalletTransferDto>> SendTransferAsync(WalletTransferRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<HoldOperationDto>> PlaceHoldAsync(HoldRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<HoldOperationDto>> CaptureHoldAsync(Guid customerId, string paymentReference, Guid actorId, CancellationToken cancellationToken = default);
    Task<OperationResult<HoldOperationDto>> ReleaseHoldAsync(Guid customerId, string paymentReference, Guid actorId, CancellationToken cancellationToken = default);
}
