using PayLink.Application.Common;
using PayLink.Application.Persistence;
using PayLink.Domain.Wallet;

namespace PayLink.Application.Wallet;

public sealed class WalletService(
    IWalletRepository wallets,
    ILedgerRepository ledger,
    IFundHoldRepository holds,
    IWalletUnitOfWork unitOfWork,
    IAgentFundingAuthorizer agentAuthorizer,
    TimeProvider timeProvider) : IWalletService
{
    private const int MaxConcurrencyAttempts = 3;

    public async Task<WalletBalanceDto?> GetWalletBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        if (wallet is null) return null;
        var (available, held) = await ledger.GetBalancesAsync(wallet.Id, cancellationToken);
        return new(wallet.Id, customerId, wallet.Currency, available + held, available, held);
    }
    public async Task<decimal?> GetAvailableBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
        => (await GetWalletBalanceAsync(customerId, cancellationToken))?.AvailableBalance;
    public async Task<decimal?> GetHeldBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
        => (await GetWalletBalanceAsync(customerId, cancellationToken))?.HeldBalance;

    public async Task<TransactionHistoryDto?> GetTransactionHistoryAsync(Guid customerId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(page), "Page must be positive and page size must be between 1 and 100.");
        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        if (wallet is null) return null;
        var entries = await ledger.GetHistoryAsync(wallet.Id, checked((page - 1) * pageSize), pageSize + 1, cancellationToken);
        return new(entries.Take(pageSize).Select(Map).ToArray(), page, pageSize, entries.Count > pageSize);
    }

    public Task<OperationResult<LedgerEntryDto>> FundSimulatedCardAsync(FundingRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidFunding(request.Amount, request.Reference, request.ActorId, out var error))
            return Task.FromResult(OperationResult<LedgerEntryDto>.Failure("invalid_funding", error!));
        if (!request.Confirmed) return Task.FromResult(OperationResult<LedgerEntryDto>.Failure("funding_not_confirmed", "Simulated card funding was not confirmed; the wallet was not credited."));
        return CreditAsync(request.CustomerId, request.Amount, request.Reference, request.ActorId, "Confirmed simulated card funding", cancellationToken);
    }

    public async Task<OperationResult<LedgerEntryDto>> FundAgentCashAsync(AgentCashFundingRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidFunding(request.Amount, request.Reference, request.AgentId, out var error)) return OperationResult<LedgerEntryDto>.Failure("invalid_funding", error!);
        if (request.AgentId == Guid.Empty || string.IsNullOrWhiteSpace(request.ConsentReference)) return OperationResult<LedgerEntryDto>.Failure("authorization_required", "Agent identity and customer consent are required.");
        if (!await agentAuthorizer.IsAuthorizedAsync(request.AgentId, request.CustomerId, request.ConsentReference, cancellationToken))
            return OperationResult<LedgerEntryDto>.Failure("unauthorized_agent", "The agent is not authorized by this customer.");
        return await CreditAsync(request.CustomerId, request.Amount, request.Reference, request.AgentId, "Authorized agent cash funding", cancellationToken);
    }

    public async Task<OperationResult<HoldOperationDto>> PlaceHoldAsync(HoldRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CustomerId == Guid.Empty || request.ActorId == Guid.Empty || string.IsNullOrWhiteSpace(request.PaymentReference) || request.Amount <= 0m || decimal.Round(request.Amount, 2) != request.Amount)
            return OperationResult<HoldOperationDto>.Failure("invalid_hold", "Customer, actor, payment reference and a positive EGP amount with at most two decimal places are required.");
        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                var result = await unitOfWork.ExecuteAsync(async ct =>
                {
                    var wallet = await wallets.GetByCustomerAsync(request.CustomerId, ct);
                    if (wallet is null) return OperationResult<HoldOperationDto>.Failure("wallet_not_found", "Wallet was not found.");
                    var existing = await holds.GetByPaymentReferenceAsync(request.PaymentReference, ct);
                    if (existing is not null)
                        return existing.WalletId == wallet.Id && existing.Amount == request.Amount
                            ? OperationResult<HoldOperationDto>.Success(Map(existing))
                            : OperationResult<HoldOperationDto>.Failure("reference_conflict", "Payment reference is already bound to a different hold.");
                    var (available, _) = await ledger.GetBalancesAsync(wallet.Id, ct);
                    if (available < request.Amount) return OperationResult<HoldOperationDto>.Failure("insufficient_funds", "Available balance is insufficient.");
                    var now = timeProvider.GetUtcNow();
                    var hold = new FundHold(Guid.NewGuid(), wallet.Id, request.PaymentReference, request.Amount, now);
                    holds.AddHold(hold);
                    ledger.AddEntry(new(Guid.NewGuid(), wallet.Id, LedgerEntryType.HoldPlaced, request.PaymentReference,
                        -request.Amount, request.Amount, "Funds reserved for payment", request.ActorId, now));
                    wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(ct);
                    return OperationResult<HoldOperationDto>.Success(Map(hold));
                }, cancellationToken);
                return result;
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts) { }
            catch (PersistenceConflictException)
            {
                var duplicate = await holds.GetByPaymentReferenceAsync(request.PaymentReference, cancellationToken);
                if (duplicate is not null && duplicate.WalletId == (await wallets.GetByCustomerAsync(request.CustomerId, cancellationToken))?.Id && duplicate.Amount == request.Amount)
                    return OperationResult<HoldOperationDto>.Success(Map(duplicate));
                return OperationResult<HoldOperationDto>.Failure("reference_conflict", "Payment reference is already in use.");
            }
        }
        return OperationResult<HoldOperationDto>.Failure("concurrent_wallet_update", "Wallet changed during concurrent operations; retry the request.");
    }

    public Task<OperationResult<HoldOperationDto>> CaptureHoldAsync(Guid customerId, string paymentReference, Guid actorId, CancellationToken cancellationToken = default)
        => ResolveHoldAsync(customerId, paymentReference, actorId, capture: true, cancellationToken);
    public Task<OperationResult<HoldOperationDto>> ReleaseHoldAsync(Guid customerId, string paymentReference, Guid actorId, CancellationToken cancellationToken = default)
        => ResolveHoldAsync(customerId, paymentReference, actorId, capture: false, cancellationToken);

    private async Task<OperationResult<HoldOperationDto>> ResolveHoldAsync(Guid customerId, string reference, Guid actorId, bool capture, CancellationToken ct)
    {
        if (customerId == Guid.Empty || actorId == Guid.Empty || string.IsNullOrWhiteSpace(reference)) return OperationResult<HoldOperationDto>.Failure("invalid_request", "Customer, actor and payment reference are required.");
        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                return await unitOfWork.ExecuteAsync(async token =>
                {
                    var wallet = await wallets.GetByCustomerAsync(customerId, token);
                    var hold = await holds.GetByPaymentReferenceAsync(reference, token);
                    if (wallet is null || hold is null || hold.WalletId != wallet.Id) return OperationResult<HoldOperationDto>.Failure("hold_not_found", "Active payment hold was not found for this wallet.");
                    if (hold.Status == (capture ? HoldStatus.Captured : HoldStatus.Released)) return OperationResult<HoldOperationDto>.Success(Map(hold));
                    if (hold.Status != HoldStatus.Active) return OperationResult<HoldOperationDto>.Failure("invalid_hold_state", $"A {hold.Status} hold cannot be {(capture ? "captured" : "released")}.");
                    var now = timeProvider.GetUtcNow();
                    if (capture) hold.Capture(now); else hold.Release(now);
                    ledger.AddEntry(new(Guid.NewGuid(), wallet.Id, capture ? LedgerEntryType.HoldCaptured : LedgerEntryType.HoldReleased,
                        reference, capture ? 0m : hold.Amount, -hold.Amount,
                        capture ? "Payment hold captured" : "Payment hold released after definite failure", actorId, now));
                    wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(token);
                    return OperationResult<HoldOperationDto>.Success(Map(hold));
                }, ct);
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts) { }
            catch (PersistenceConflictException) when (attempt + 1 < MaxConcurrencyAttempts) { }
            catch (WalletConcurrencyException) { return OperationResult<HoldOperationDto>.Failure("concurrent_wallet_update", "Wallet changed during the operation; retry the request."); }
            catch (PersistenceConflictException) { return OperationResult<HoldOperationDto>.Failure("duplicate_operation", "The financial operation was already recorded."); }
            catch (InvalidOperationException ex) { return OperationResult<HoldOperationDto>.Failure("invalid_hold_state", ex.Message); }
        }
        return OperationResult<HoldOperationDto>.Failure("concurrent_wallet_update", "Wallet changed repeatedly during the operation; retry the request.");
    }

    private async Task<OperationResult<LedgerEntryDto>> CreditAsync(Guid customerId, decimal amount, string reference, Guid actorId, string description, CancellationToken ct)
    {
        if (customerId == Guid.Empty) return OperationResult<LedgerEntryDto>.Failure("invalid_customer", "Customer is required.");
        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                return await unitOfWork.ExecuteAsync(async token =>
                {
                    var wallet = await wallets.GetByCustomerAsync(customerId, token);
                    if (wallet is null) return OperationResult<LedgerEntryDto>.Failure("wallet_not_found", "Wallet was not found.");
                    var existing = await ledger.GetByReferenceAsync(reference, token);
                    if (existing is not null)
                        return existing.WalletId == wallet.Id && existing.Type == LedgerEntryType.FundingCredit && existing.AvailableDelta == amount
                            ? OperationResult<LedgerEntryDto>.Success(Map(existing))
                            : OperationResult<LedgerEntryDto>.Failure("reference_conflict", "Funding reference is already in use.");
                    var now = timeProvider.GetUtcNow();
                    var entry = new LedgerEntry(Guid.NewGuid(), wallet.Id, LedgerEntryType.FundingCredit, reference, amount, 0m, description, actorId, now);
                    ledger.AddEntry(entry); wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(token);
                    return OperationResult<LedgerEntryDto>.Success(Map(entry));
                }, ct);
            }
            catch (PersistenceConflictException)
            {
                var existing = await ledger.GetByReferenceAsync(reference, ct);
                var wallet = await wallets.GetByCustomerAsync(customerId, ct);
                return existing is not null && existing.WalletId == wallet?.Id && existing.Type == LedgerEntryType.FundingCredit && existing.AvailableDelta == amount
                    ? OperationResult<LedgerEntryDto>.Success(Map(existing))
                    : OperationResult<LedgerEntryDto>.Failure("reference_conflict", "Funding reference is already in use.");
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts) { }
            catch (WalletConcurrencyException) { return OperationResult<LedgerEntryDto>.Failure("concurrent_wallet_update", "Wallet changed repeatedly during funding; retry the request."); }
        }
        return OperationResult<LedgerEntryDto>.Failure("concurrent_wallet_update", "Wallet changed repeatedly during funding; retry the request.");
    }

    private static bool ValidFunding(decimal amount, string reference, Guid actor, out string? error)
    {
        error = null;
        if (amount <= 0m || decimal.Round(amount, 2) != amount) error = "Funding amount must be positive EGP with at most two decimal places.";
        else if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 100) error = "A unique funding reference of at most 100 characters is required.";
        else if (actor == Guid.Empty) error = "A funding actor is required.";
        return error is null;
    }
    private static LedgerEntryDto Map(LedgerEntry e) => new(e.Id, e.Type, e.Reference, e.AvailableDelta, e.HeldDelta, e.Description, e.CreatedAt);
    private static HoldOperationDto Map(FundHold h) => new(h.Id, h.WalletId, h.PaymentReference, h.Amount, h.Status);
}
