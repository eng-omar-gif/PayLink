# Accounts and Wallet Integration Contract

## Module boundary

`IWalletService` in `src/PayLink.Application/Wallet/WalletContracts.cs` is the Payment Processing module's public wallet boundary. Payment Processing should depend on this interface through dependency injection and must not reference `PayLink.Infrastructure` or its repository.

`PlaceHoldAsync` reserves the complete payment total (bill principal plus service fee) under the immutable payment reference. A repeated request with the same wallet, reference, and amount returns the existing hold; a different amount is a conflict. `CaptureHoldAsync` is called only after a definite biller success. `ReleaseHoldAsync` is called only after a definite failure. A timeout or `Unknown` result must call neither operation, so the hold remains active while retries or reconciliation establish the outcome. Resolution is idempotent for the same final action; a captured hold cannot be released and a released hold cannot be captured.

## Financial records

Wallet balances are calculated by summing append-only `WalletLedgerEntries` deltas. A hold moves value from the available bucket to the held bucket. Capture removes it from held value; release moves it from held value back to available. Every entry carries a wallet, reference, actor, timestamp, and reason. `Wallets.Revision` is a concurrency token only; it is never a balance.

SQL Server serializable transactions, the wallet revision concurrency token, unique ledger-reference/type and payment-hold-reference indexes, and exact `decimal(18,2)` columns protect updates from races and duplicates. Customer registration and wallet creation share one database transaction.

## API and authorization integration

The API currently has no authentication provider in the repository. Wallet routes accept a customer ID for local integration, so they must not be exposed to untrusted clients until the authentication module binds that ID to the authenticated principal and restricts verification approval to administrators. Agent cash funding additionally checks an active `AgentFundingConsents` row; the account/identity module must own and create/revoke those rows after verifying the agent and customer consent.

## Known boundary

This module owns the customer wallet subledger, not payment orchestration or the wider system accounting accounts. Payment Processing chooses when to capture or release. Fee income, biller principal, agent commission, system-wide audit logs, role/consent administration, and authenticated API policies remain integration work for their owning modules.
