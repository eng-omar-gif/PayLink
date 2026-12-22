using PayLink.Application.Common;
using PayLink.Application.Persistence;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using WalletEntity = PayLink.Domain.Wallet.Wallet;

namespace PayLink.Application.Wallet;

public sealed class WalletService(
    IAccountRepository accounts,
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
        if (wallet is null)
        {
            return null;
        }

        var (available, held) = await ledger.GetBalancesAsync(wallet.Id, cancellationToken);
        return new(wallet.PublicIdentifier, customerId, wallet.Currency, available + held, available, held);
    }
    public async Task<decimal?> GetAvailableBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
        => (await GetWalletBalanceAsync(customerId, cancellationToken))?.AvailableBalance;
    public async Task<decimal?> GetHeldBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
        => (await GetWalletBalanceAsync(customerId, cancellationToken))?.HeldBalance;

    public async Task<TransactionHistoryDto?> GetTransactionHistoryAsync(Guid customerId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be positive and page size must be between 1 and 100.");
        }

        var wallet = await wallets.GetByCustomerAsync(customerId, cancellationToken);
        if (wallet is null)
        {
            return null;
        }

        var entries = await ledger.GetHistoryAsync(wallet.Id, checked((page - 1) * pageSize), pageSize + 1, cancellationToken);
        return new(entries.Take(pageSize).Select(Map).ToArray(), page, pageSize, entries.Count > pageSize);
    }

    public Task<OperationResult<LedgerEntryDto>> FundSimulatedCardAsync(FundingRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidFunding(request.Amount, request.Reference, request.ActorId, out var error))
        {
            return Task.FromResult(OperationResult<LedgerEntryDto>.Failure("invalid_funding", error!));
        }

        if (!request.Confirmed)
        {
            return Task.FromResult(OperationResult<LedgerEntryDto>.Failure(
                "funding_not_confirmed",
                "Simulated card funding was not confirmed; the wallet was not credited."));
        }
        return CreditAsync(request.CustomerId, request.Amount, request.Reference, request.ActorId, "Confirmed simulated card funding", cancellationToken);
    }

    public Task<OperationResult<LedgerEntryDto>> CreditRefundAsync(Guid customerId, decimal amount, string reference, Guid actorId, CancellationToken cancellationToken = default)
        => CreditAsync(customerId, amount, reference, actorId, "Approved completed-payment refund", cancellationToken, LedgerEntryType.RefundCredit);

    public Task<OperationResult<LedgerEntryDto>> CreditAgentCommissionAsync(Guid agentCustomerId, decimal amount, string reference, Guid actorId, CancellationToken cancellationToken = default)
        => CreditAsync(agentCustomerId, amount, reference, actorId, "Commission for completed bill payment", cancellationToken, LedgerEntryType.AgentCommissionCredit);

    public async Task<OperationResult<bool>> GrantAgentPaymentConsentAsync(Guid customerId, Guid agentCustomerId,
        string consentReference, CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty || agentCustomerId == Guid.Empty || customerId == agentCustomerId
            || string.IsNullOrWhiteSpace(consentReference) || consentReference.Trim().Length > 100)
        {
            return OperationResult<bool>.Failure("invalid_consent", "Customer, agent, and a unique consent reference are required.");
        }

        var customer = await accounts.GetCustomerAsync(customerId, cancellationToken);
        var agent = await accounts.GetCustomerAsync(agentCustomerId, cancellationToken);
        if (customer?.Status != AccountStatus.Active || agent?.Status != AccountStatus.Active || agent.IsAgent != true)
        {
            return OperationResult<bool>.Failure("agent_not_available", "An active, administrator-approved agent account is required.");
        }

        try
        {
            await agentAuthorizer.GrantAsync(agentCustomerId, customerId, consentReference.Trim(), timeProvider.GetUtcNow(), cancellationToken);
            return OperationResult<bool>.Success(true);
        }
        catch (PersistenceConflictException)
        {
            return await agentAuthorizer.IsAuthorizedAsync(agentCustomerId, customerId, consentReference.Trim(), cancellationToken)
                ? OperationResult<bool>.Success(true)
                : OperationResult<bool>.Failure("consent_reference_conflict", "This consent reference is already used.");
        }
    }

    public async Task<OperationResult<LedgerEntryDto>> FundAgentCashAsync(AgentCashFundingRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidFunding(request.Amount, request.Reference, request.AgentId, out var error))
        {
            return OperationResult<LedgerEntryDto>.Failure("invalid_funding", error!);
        }

        if (request.AgentId == Guid.Empty || string.IsNullOrWhiteSpace(request.ConsentReference))
        {
            return OperationResult<LedgerEntryDto>.Failure(
                "authorization_required",
                "Agent identity and customer consent are required.");
        }

        if (!await agentAuthorizer.IsAuthorizedAsync(request.AgentId, request.CustomerId, request.ConsentReference, cancellationToken))
        {
            return OperationResult<LedgerEntryDto>.Failure("unauthorized_agent", "The agent is not authorized by this customer.");
        }

        return await CreditAsync(request.CustomerId, request.Amount, request.Reference, request.AgentId, "Authorized agent cash funding", cancellationToken);
    }

    public async Task<OperationResult<WalletTransferDto>> SendTransferAsync(WalletTransferRequest request, CancellationToken cancellationToken = default)
    {
        var contact = request.RecipientContactIdentifier?.Trim().ToUpperInvariant();
        if (request.SenderCustomerId == Guid.Empty || request.ActorId != request.SenderCustomerId)
        {
            return OperationResult<WalletTransferDto>.Failure("invalid_sender", "An authenticated sender is required.");
        }

        if (string.IsNullOrWhiteSpace(contact) || contact.Length > 200)
        {
            return OperationResult<WalletTransferDto>.Failure("invalid_recipient", "Enter the recipient's registered email or phone number.");
        }

        if (request.Amount <= 0m || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return OperationResult<WalletTransferDto>.Failure("invalid_amount", "Transfer amount must be positive EGP with at most two decimal places.");
        }

        if (request.Note?.Length > 120)
        {
            return OperationResult<WalletTransferDto>.Failure("invalid_note", "Transfer note must be at most 120 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Trim().Length > 100)
        {
            return OperationResult<WalletTransferDto>.Failure("invalid_reference", "A transfer reference is required.");
        }

        var recipient = await accounts.GetByContactAsync(contact, cancellationToken);
        if (recipient is null || recipient.Status != AccountStatus.Active)
        {
            return OperationResult<WalletTransferDto>.Failure("recipient_not_found", "No active PayLink customer was found for that email or phone number.");
        }

        if (recipient.Id == request.SenderCustomerId)
        {
            return OperationResult<WalletTransferDto>.Failure("self_transfer", "You cannot transfer money to your own account.");
        }

        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                return await unitOfWork.ExecuteAsync(async ct =>
                {
                    var activeRecipient = await accounts.GetCustomerAsync(recipient.Id, ct);
                    if (activeRecipient is null || activeRecipient.Status != AccountStatus.Active)
                    {
                        return OperationResult<WalletTransferDto>.Failure("recipient_not_found", "The recipient account is not active.");
                    }

                    WalletEntity? senderWallet;
                    WalletEntity? recipientWallet;
                    // Load both wallets in customer ID order so concurrent transfers use a consistent order.
                    if (request.SenderCustomerId.CompareTo(recipient.Id) < 0)
                    {
                        senderWallet = await wallets.GetByCustomerAsync(request.SenderCustomerId, ct);
                        recipientWallet = await wallets.GetByCustomerAsync(recipient.Id, ct);
                    }
                    else
                    {
                        recipientWallet = await wallets.GetByCustomerAsync(recipient.Id, ct);
                        senderWallet = await wallets.GetByCustomerAsync(request.SenderCustomerId, ct);
                    }
                    if (senderWallet is null || recipientWallet is null)
                    {
                        return OperationResult<WalletTransferDto>.Failure("wallet_not_found", "A sender or recipient wallet was not found.");
                    }

                    var prior = await ledger.GetTransferEntriesByReferenceAsync(request.Reference.Trim(), ct);
                    if (prior.Count > 0)
                    {
                        return ExistingTransfer(prior, senderWallet.Id, recipientWallet.Id, recipient.Id, activeRecipient.DisplayName, request.Amount);
                    }

                    var (available, _) = await ledger.GetBalancesAsync(senderWallet.Id, ct);
                    if (available < request.Amount)
                    {
                        return OperationResult<WalletTransferDto>.Failure("insufficient_funds", "Available balance is insufficient for this transfer.");
                    }

                    var now = timeProvider.GetUtcNow();
                    var safeNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
                    var activeSender = await accounts.GetCustomerAsync(request.SenderCustomerId, ct);
                    var senderName = activeSender?.DisplayName ?? "PayLink customer";
                    var debitDescription = safeNote is null
                        ? $"Transfer sent to {activeRecipient.DisplayName}"
                        : $"Transfer sent to {activeRecipient.DisplayName}: {safeNote}";
                    var creditDescription = safeNote is null
                        ? $"Transfer received from {senderName}"
                        : $"Transfer received from {senderName}: {safeNote}";
                    // The debit and credit share one reference and transaction so a transfer is recorded as a pair.
                    ledger.AddEntry(new(Guid.NewGuid(), senderWallet.Id, LedgerEntryType.TransferDebit, request.Reference.Trim(),
                        -request.Amount, 0m, debitDescription, request.SenderCustomerId, now));
                    ledger.AddEntry(new(Guid.NewGuid(), recipientWallet.Id, LedgerEntryType.TransferCredit, request.Reference.Trim(),
                        request.Amount, 0m, creditDescription, request.SenderCustomerId, now));
                    wallets.MarkFinancialChange(senderWallet);
                    wallets.MarkFinancialChange(recipientWallet);
                    await unitOfWork.SaveChangesAsync(ct);
                    return OperationResult<WalletTransferDto>.Success(new(request.Reference.Trim(), recipient.Id, activeRecipient.DisplayName, request.Amount, now));
                }, cancellationToken);
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts)
            {
            }
            catch (PersistenceConflictException)
            {
                var prior = await ledger.GetTransferEntriesByReferenceAsync(request.Reference.Trim(), cancellationToken);
                var senderWallet = await wallets.GetByCustomerAsync(request.SenderCustomerId, cancellationToken);
                var recipientWallet = await wallets.GetByCustomerAsync(recipient.Id, cancellationToken);
                var existing = ExistingTransfer(prior, senderWallet?.Id, recipientWallet?.Id, recipient.Id, recipient.DisplayName, request.Amount);
                return existing.Succeeded
                    ? existing
                    : OperationResult<WalletTransferDto>.Failure("reference_conflict", "This transfer reference is already used by another operation.");
            }
            catch (WalletConcurrencyException)
            {
                return OperationResult<WalletTransferDto>.Failure("concurrent_wallet_update", "Wallets changed repeatedly during the transfer; retry the same request.");
            }
        }
        return OperationResult<WalletTransferDto>.Failure("concurrent_wallet_update", "Wallets changed repeatedly during the transfer; retry the same request.");
    }

    public async Task<OperationResult<HoldOperationDto>> PlaceHoldAsync(HoldRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CustomerId == Guid.Empty || request.ActorId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.PaymentReference) || request.Amount <= 0m
            || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return OperationResult<HoldOperationDto>.Failure(
                "invalid_hold",
                "Customer, actor, payment reference and a positive EGP amount with at most two decimal places are required.");
        }
        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                var result = await unitOfWork.ExecuteAsync(async ct =>
                {
                    var wallet = await wallets.GetByCustomerAsync(request.CustomerId, ct);
                    if (wallet is null)
                    {
                        return OperationResult<HoldOperationDto>.Failure("wallet_not_found", "Wallet was not found.");
                    }

                    var existing = await holds.GetByPaymentReferenceAsync(request.PaymentReference, ct);
                    if (existing is not null)
                    {
                        return existing.WalletId == wallet.Id && existing.Amount == request.Amount
                            ? OperationResult<HoldOperationDto>.Success(Map(existing))
                            : OperationResult<HoldOperationDto>.Failure("reference_conflict", "Payment reference is already bound to a different hold.");
                    }

                    var (available, _) = await ledger.GetBalancesAsync(wallet.Id, ct);
                    if (available < request.Amount)
                    {
                        return OperationResult<HoldOperationDto>.Failure("insufficient_funds", "Available balance is insufficient.");
                    }

                    var now = timeProvider.GetUtcNow();
                    var hold = new FundHold(Guid.NewGuid(), wallet.Id, request.PaymentReference, request.Amount, now);
                    holds.AddHold(hold);
                    // Reserving funds moves the amount from available to held until the biller outcome is known.
                    ledger.AddEntry(new(Guid.NewGuid(), wallet.Id, LedgerEntryType.HoldPlaced, request.PaymentReference,
                        -request.Amount, request.Amount, "Funds reserved for payment", request.ActorId, now));
                    wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(ct);
                    return OperationResult<HoldOperationDto>.Success(Map(hold));
                }, cancellationToken);
                return result;
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts)
            {
            }
            catch (PersistenceConflictException)
            {
                var duplicate = await holds.GetByPaymentReferenceAsync(request.PaymentReference, cancellationToken);
                if (duplicate is not null
                    && duplicate.WalletId == (await wallets.GetByCustomerAsync(request.CustomerId, cancellationToken))?.Id
                    && duplicate.Amount == request.Amount)
                {
                    return OperationResult<HoldOperationDto>.Success(Map(duplicate));
                }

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
        if (customerId == Guid.Empty || actorId == Guid.Empty || string.IsNullOrWhiteSpace(reference))
        {
            return OperationResult<HoldOperationDto>.Failure(
                "invalid_request",
                "Customer, actor and payment reference are required.");
        }

        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                return await unitOfWork.ExecuteAsync(async token =>
                {
                    var wallet = await wallets.GetByCustomerAsync(customerId, token);
                    var hold = await holds.GetByPaymentReferenceAsync(reference, token);
                    if (wallet is null || hold is null || hold.WalletId != wallet.Id)
                    {
                        return OperationResult<HoldOperationDto>.Failure(
                            "hold_not_found",
                            "Active payment hold was not found for this wallet.");
                    }

                    if (hold.Status == (capture ? HoldStatus.Captured : HoldStatus.Released))
                    {
                        return OperationResult<HoldOperationDto>.Success(Map(hold));
                    }

                    if (hold.Status != HoldStatus.Active)
                    {
                        return OperationResult<HoldOperationDto>.Failure(
                            "invalid_hold_state",
                            $"A {hold.Status} hold cannot be {(capture ? "captured" : "released")}.");
                    }

                    var now = timeProvider.GetUtcNow();
                    if (capture)
                    {
                        hold.Capture(now);
                    }
                    else
                    {
                        hold.Release(now);
                    }

                    ledger.AddEntry(new(Guid.NewGuid(), wallet.Id, capture ? LedgerEntryType.HoldCaptured : LedgerEntryType.HoldReleased,
                        reference, capture ? 0m : hold.Amount, -hold.Amount,
                        capture ? "Payment hold captured" : "Payment hold released after definite failure", actorId, now));
                    wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(token);
                    return OperationResult<HoldOperationDto>.Success(Map(hold));
                }, ct);
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts)
            {
            }
            catch (PersistenceConflictException) when (attempt + 1 < MaxConcurrencyAttempts)
            {
            }
            catch (WalletConcurrencyException)
            {
                return OperationResult<HoldOperationDto>.Failure(
                    "concurrent_wallet_update",
                    "Wallet changed during the operation; retry the request.");
            }
            catch (PersistenceConflictException)
            {
                return OperationResult<HoldOperationDto>.Failure(
                    "duplicate_operation",
                    "The financial operation was already recorded.");
            }
            catch (InvalidOperationException ex)
            {
                return OperationResult<HoldOperationDto>.Failure("invalid_hold_state", ex.Message);
            }
        }
        return OperationResult<HoldOperationDto>.Failure("concurrent_wallet_update", "Wallet changed repeatedly during the operation; retry the request.");
    }

    private async Task<OperationResult<LedgerEntryDto>> CreditAsync(Guid customerId, decimal amount, string reference, Guid actorId, string description, CancellationToken ct,
        LedgerEntryType entryType = LedgerEntryType.FundingCredit)
    {
        if (customerId == Guid.Empty)
        {
            return OperationResult<LedgerEntryDto>.Failure("invalid_customer", "Customer is required.");
        }

        for (var attempt = 0; attempt < MaxConcurrencyAttempts; attempt++)
        {
            try
            {
                return await unitOfWork.ExecuteAsync(async token =>
                {
                    var wallet = await wallets.GetByCustomerAsync(customerId, token);
                    if (wallet is null)
                    {
                        return OperationResult<LedgerEntryDto>.Failure("wallet_not_found", "Wallet was not found.");
                    }

                    var existing = await ledger.GetByReferenceAsync(reference, token);
                    if (existing is not null)
                    {
                        return existing.WalletId == wallet.Id && existing.Type == entryType && existing.AvailableDelta == amount
                            ? OperationResult<LedgerEntryDto>.Success(Map(existing))
                            : OperationResult<LedgerEntryDto>.Failure("reference_conflict", "Funding reference is already in use.");
                    }

                    var now = timeProvider.GetUtcNow();
                    var entry = new LedgerEntry(Guid.NewGuid(), wallet.Id, entryType, reference, amount, 0m, description, actorId, now);
                    ledger.AddEntry(entry);
                    wallets.MarkFinancialChange(wallet);
                    await unitOfWork.SaveChangesAsync(token);
                    return OperationResult<LedgerEntryDto>.Success(Map(entry));
                }, ct);
            }
            catch (PersistenceConflictException)
            {
                var existing = await ledger.GetByReferenceAsync(reference, ct);
                var wallet = await wallets.GetByCustomerAsync(customerId, ct);
                return existing is not null && existing.WalletId == wallet?.Id && existing.Type == entryType && existing.AvailableDelta == amount
                    ? OperationResult<LedgerEntryDto>.Success(Map(existing))
                    : OperationResult<LedgerEntryDto>.Failure("reference_conflict", "Funding reference is already in use.");
            }
            catch (WalletConcurrencyException) when (attempt + 1 < MaxConcurrencyAttempts)
            {
            }
            catch (WalletConcurrencyException)
            {
                return OperationResult<LedgerEntryDto>.Failure(
                    "concurrent_wallet_update",
                    "Wallet changed repeatedly during funding; retry the request.");
            }
        }
        return OperationResult<LedgerEntryDto>.Failure("concurrent_wallet_update", "Wallet changed repeatedly during funding; retry the request.");
    }

    private static bool ValidFunding(decimal amount, string reference, Guid actor, out string? error)
    {
        error = null;
        if (amount <= 0m || decimal.Round(amount, 2) != amount)
        {
            error = "Funding amount must be positive EGP with at most two decimal places.";
        }
        else if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 100)
        {
            error = "A unique funding reference of at most 100 characters is required.";
        }
        else if (actor == Guid.Empty)
        {
            error = "A funding actor is required.";
        }

        return error is null;
    }
    private static OperationResult<WalletTransferDto> ExistingTransfer(IReadOnlyList<LedgerEntry> entries,
        Guid? senderWalletId, Guid? recipientWalletId, Guid recipientId, string recipientName, decimal amount)
    {
        var debit = entries.SingleOrDefault(x => x.Type == LedgerEntryType.TransferDebit);
        var credit = entries.SingleOrDefault(x => x.Type == LedgerEntryType.TransferCredit);
        if (entries.Count == 2 && debit is not null && credit is not null
            && debit.WalletId == senderWalletId && credit.WalletId == recipientWalletId
            && debit.AvailableDelta == -amount && credit.AvailableDelta == amount)
        {
            return OperationResult<WalletTransferDto>.Success(new(debit.Reference, recipientId, recipientName, amount, debit.CreatedAt));
        }

        return OperationResult<WalletTransferDto>.Failure("reference_conflict", "This transfer reference is already used by another operation.");
    }
    private static LedgerEntryDto Map(LedgerEntry e) => new(e.Id, e.Type, e.Reference, e.AvailableDelta, e.HeldDelta, e.Description, e.CreatedAt);
    private static HoldOperationDto Map(FundHold h) => new(h.Id, h.WalletId, h.PaymentReference, h.Amount, h.Status);
}
