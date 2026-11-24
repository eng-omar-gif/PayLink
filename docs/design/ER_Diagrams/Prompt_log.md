# Prompt Log – PayLink ER Diagram

## Entry 1 – Generating the Initial ER Diagram

**Task:** Create the initial Entity Relationship Diagram for the PayLink system.

**Prompt:**

"I am working on a university software engineering project called PayLink, a digital wallet and bill payment system.

Create a complete Entity Relationship Diagram using PlantUML Information Engineering notation.

The system uses ASP.NET Core Web API, Angular, SQL Server, and Entity Framework Core.

The ERD must cover the main system requirements, including:
- Users and roles.
- Wallets and financial ledger entries.
- Billers and biller services.
- Payments and payment status history.
- Payment quotes and idempotency.
- Fees, promotions, and agent commissions.
- Fraud checks and transaction limits.
- Notifications and notification attempts.
- Audit logs.
- Daily reconciliation and settlement files.

Use appropriate SQL Server data types, Primary Keys, Foreign Keys, unique constraints, and correct relationship cardinalities.

Make sure the design supports the payment lifecycle and financial consistency requirements.

Provide the complete PlantUML code, entity descriptions, design decisions, and validation."

**AI Output:**

Claude generated an initial ER Diagram containing 16 initially suggested entities and additional entities to support the system requirements.

The generated design included:
- Users, Wallets, and WalletLedgerEntries.
- Billers and BillerServices.
- Payments, PaymentQuotes, and PaymentStatusHistory.
- IdempotencyKeys.
- FeeRules and Promotions.
- AgentCommissions.
- Notifications and NotificationAttempts.
- AuditLogs.
- ReconciliationRuns and ReconciliationRecords.

Claude also introduced additional entities such as AccountBlocks, AgentConsents, WalletFundings, DailyExposures, BillerRequests, BillerCallbackEvents, and SettlementFiles.

**Result:** An initial ER Diagram was generated using PlantUML.

---

## Entry 2 – Reviewing the Generated ER Diagram

**Task:** Review the generated ER Diagram and identify design problems.

**Prompt:**

"Review the generated PayLink ER Diagram carefully.

Check the database structure, entity relationships, primary keys, foreign keys, cardinalities, and constraints.

Verify that the design supports the project business rules, especially:
- Preventing duplicate payments.
- Preventing negative wallet balances.
- Handling wallet holds and releases.
- Keeping Unknown payments financially safe.
- Recording payment status changes.
- Handling duplicate biller callbacks.
- Supporting daily reconciliation.
- Maintaining audit records for financial operations.

Identify missing entities, incorrect relationships, missing constraints, and any database design issues.

Do not redesign the diagram yet. First provide a detailed review and explain the required corrections."

**AI Output:**

The review identified several areas that needed improvement:

1. `WalletLedgerEntries`: The HoldResolutionKey definition needed clarification, along with an appropriate uniqueness mechanism to prevent duplicate hold releases.
2. `DailyExposures`: A unique constraint was needed on CustomerUserId and BusinessDate.
3. `BillerCallbackEvents`: Duplicate callback handling needed a clear uniqueness strategy.
4. `ReconciliationRuns`: The unique constraint on SettlementFileId could prevent rerunning reconciliation for the same file.
5. Fraud Checks: A separate entity for recording fraud-check results was recommended.
6. Additional constraints were suggested for wallet funding references, payment status history, and biller requests.
7. Agent consent consistency needed further validation.

**Result:** The initial design was considered a good starting point, but several improvements were identified before final approval.

---

## Entry 3 – Improving the ER Diagram

**Task:** Prepare a revised ER Diagram based on the review findings.

**Prompt:**

"I reviewed your generated PayLink ER Diagram. The overall structure is good, and I want you to improve the existing design rather than redesigning it from scratch.

Apply the following corrections:

- Correct the HoldResolutionKey definition and specify its computed-column expression.
- Define an appropriate unique filtered index to prevent duplicate hold releases.
- Add a unique constraint on (CustomerUserId, BusinessDate) in DailyExposures.
- Add duplicate callback protection in BillerCallbackEvents.
- Review the SettlementFileId uniqueness constraint in ReconciliationRuns and allow multiple runs for the same file if rerunning reconciliation is supported.
- Consider adding a FraudCheckResults entity.
- Ensure the design can support velocity checks, including rejected attempts.
- Add a unique constraint for WalletFundings.FundingReference.
- Add a unique constraint on (PaymentId, SequenceNo) in PaymentStatusHistory.
- Add a unique constraint on (PaymentId, RequestType, SequenceNo) in BillerRequests.
- Review nullable unique fields and SQL Server filtered indexes.
- Ensure AgentConsents are consistent with the customer and agent stored in Payments.

Preserve the existing entities and relationships unless there is a clear technical reason to change them.

Keep the design compatible with SQL Server and Entity Framework Core.

Provide the complete revised PlantUML ER Diagram code, not only the changed parts."

**AI Output:**

A detailed improvement prompt was prepared to address the identified database design issues while preserving the existing structure.

**Result:** The ER Diagram improvement stage was defined. The revised diagram still needs to be generated and reviewed before it can be considered the final approved version.

---

## Human Verification

The team must verify the final ER Diagram manually:

- Every Foreign Key references a valid Primary Key.
- All relationships have correct cardinalities.
- The diagram contains at least 10 entities.
- Financial amounts use exact decimal data types.
- Duplicate payments and duplicate financial releases are prevented.
- Unknown payments do not release held funds automatically.
- The database supports the Pay Bill and Release Held Funds sequence diagrams.
- Database constraints and application-level responsibilities are clearly distinguished.
- The PlantUML code renders successfully.

**Final Status:** Initial ER Diagram generated and reviewed. Corrections identified; final revised version pending validation.