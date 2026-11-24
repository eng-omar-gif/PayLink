# 1. Main System Modules and Their Relationships

## 1.1 Main System Modules

The PayLink system is organized into eight main modules. Each module is responsible for a specific part of the system, while communicating with other modules to complete the overall payment process.

### 1. Accounts & Wallet Module
**Responsibilities:**
- Manage customer, agent, and administrator accounts.
- Handle user registration and verification levels.
- Manage customer wallet balances.
- Support wallet funding operations.
- Maintain wallet ledger entries.
- Manage available and held balances.

### 2. Biller Catalog Module
**Responsibilities:**
- Manage registered billers.
- Manage biller services, such as electricity, water, mobile, and internet.
- Store the required fields for each service.
- Provide available services to customers.
- Validate service information before payment processing.

### 3. Payment Processing Module
**Responsibilities:**
- Handle bill payment requests.
- Validate payment quotes.
- Manage payment idempotency to prevent duplicate payments.
- Control the payment lifecycle and status transitions.
- Coordinate wallet holds and payment completion.
- Handle failed, completed, and unknown payment states.
- Maintain payment status history.

### 4. Biller Integration Module
**Responsibilities:**
- Communicate with external biller systems.
- Send payment requests to billers.
- Handle different biller communication protocols.
- Process synchronous responses and asynchronous callbacks.
- Handle biller timeouts and communication failures.
- Provide a consistent integration interface for the Payment Processing Module.

### 5. Fees & Commissions Module
**Responsibilities:**
- Calculate service fees.
- Apply discounts and promotions.
- Manage configurable fee rules.
- Calculate agent commissions.
- Record commission transactions after successful payments.

### 6. Fraud Checks Module
**Responsibilities:**
- Validate payment limits.
- Check account restrictions and blocked accounts.
- Monitor transaction velocity.
- Enforce daily payment exposure limits.
- Reject suspicious or unauthorized payment requests.

### 7. Notifications Module
**Responsibilities:**
- Send payment notifications through supported channels.
- Notify customers about payment status changes.
- Manage notification attempts.
- Retry failed notification deliveries.
- Track delivered and undelivered notifications.

### 8. Reconciliation Module
**Responsibilities:**
- Process biller settlement files.
- Compare internal payment records with external biller records.
- Identify missing or inconsistent transactions.
- Investigate payments with an Unknown status.
- Generate reconciliation reports.
- Provide verified reconciliation results to the Payment Processing Module.

### Cross-Cutting Concern: Audit Logging

Audit Logging is not considered a separate main business module. Instead, it is a cross-cutting concern used throughout the system.

It records important system and financial operations, including:
- Who performed an operation.
- When the operation occurred.
- What action was performed.
- Why the action was performed, when applicable.

All important financial operations must have corresponding audit records.

## 1.2 Relationships Between Modules

The modules interact with each other to complete the payment process.

| Source Module | Target Module | Relationship |
|---|---|---|
| Payment Processing | Accounts & Wallet | Checks wallet information and requests funds to be held or released. |
| Payment Processing | Biller Catalog | Retrieves biller services and validates service information. |
| Payment Processing | Fraud Checks | Requests fraud and transaction-limit validation. |
| Payment Processing | Fees & Commissions | Calculates applicable fees, discounts, and commissions. |
| Payment Processing | Biller Integration | Sends payment requests and receives biller responses. |
| Payment Processing | Notifications | Requests customer notifications when appropriate payment outcomes are reached. |
| Biller Integration | Reconciliation | Provides biller transaction information for reconciliation. |
| Reconciliation | Payment Processing | Provides verified results for resolving Unknown payments. |
| Fees & Commissions | Accounts & Wallet | Records agent commission credits after successful payments. |
| All Main Modules | Audit Logging | Records important operations and financial activities. |

## 1.3 High-Level Payment Process

The following steps describe how the main modules work together during a bill payment:

1. The customer selects a service from the Biller Catalog.
2. Payment Processing validates the payment information and quote.
3. Fraud Checks validates the account, transaction limits, and suspicious activity rules.
4. Fees & Commissions calculates the applicable service fee and discounts.
5. Accounts & Wallet checks the available balance and places a hold on the required amount.
6. Payment Processing sends the payment request through Biller Integration.
7. Biller Integration communicates with the external biller and returns the response or processes a later callback.
8. Payment Processing updates the payment status based on the confirmed result.
9. Accounts & Wallet records the corresponding financial movements.
10. Fees & Commissions records applicable agent commissions after successful completion.
11. Notifications informs the customer about the confirmed payment outcome.
12. Reconciliation verifies payment records against biller settlement information, especially for unresolved transactions.

---

# 2. Main Database Entities and Required Tables

## 2.1 Database Overview

The PayLink database is designed to support user accounts, digital wallets, biller services, payment processing, fees, fraud prevention, notifications, auditing, and reconciliation.

The database contains the following main entities, grouped according to their related system modules.

## 2.2 Main Database Tables

### A. Accounts & Wallet Module

| # | Table Name | Description |
|---|---|---|
| 1 | Users | Stores customer, agent, administrator, and support user information. |
| 2 | Wallets | Stores wallet information, including available and held balances. |
| 3 | WalletFundings | Records wallet funding operations and their references. |
| 4 | WalletLedgerEntries | Records wallet financial movements, including credits, debits, holds, and releases. |

### B. Biller Catalog Module

| # | Table Name | Description |
|---|---|---|
| 5 | Billers | Stores information about external biller providers. |
| 6 | BillerServices | Stores the services offered by each biller. |
| 7 | BillerServiceFields | Defines the required input fields for each biller service. |

### C. Payment Processing Module

| # | Table Name | Description |
|---|---|---|
| 8 | Payments | Stores payment transactions, amounts, fees, and current statuses. |
| 9 | PaymentQuotes | Stores payment quotations before a payment is submitted. |
| 10 | QuoteFieldValues | Stores the values entered for the fields required by a payment quote. |
| 11 | IdempotencyKeys | Prevents duplicate payment operations by storing request keys and fingerprints. |
| 12 | PaymentStatusHistory | Records the history of payment status transitions. |
| 13 | AgentConsents | Records customer consent for payments performed through agents. |

### D. Biller Integration Module

| # | Table Name | Description |
|---|---|---|
| 14 | BillerRequests | Stores requests sent to external billers and their responses. |
| 15 | BillerCallbackEvents | Stores asynchronous callback events received from billers and supports duplicate-event detection. |

### E. Fees & Commissions Module

| # | Table Name | Description |
|---|---|---|
| 16 | FeeRules | Stores configurable service fee rules. |
| 17 | Promotions | Stores promotional offers and their validity periods. |
| 18 | AgentCommissions | Records commissions earned by agents from successful payments. |

### F. Fraud Checks Module

| # | Table Name | Description |
|---|---|---|
| 19 | AccountBlocks | Stores account blocking information and related details. |
| 20 | DailyExposures | Tracks reserved and consumed payment amounts for daily limits. |
| 21 | LimitPolicies | Stores transaction and account payment limit policies. |

### G. Notifications Module

| # | Table Name | Description |
|---|---|---|
| 22 | Notifications | Stores notification records and their delivery status. |
| 23 | NotificationAttempts | Records individual notification delivery attempts and their results. |

### H. Audit & Reconciliation

| # | Table Name | Description |
|---|---|---|
| 24 | AuditLogs | Stores records of important system and financial operations. |
| 25 | SettlementFiles | Stores metadata about settlement files received from billers. |
| 26 | ReconciliationRuns | Stores reconciliation execution records. |
| 27 | ReconciliationRecords | Stores individual reconciliation results and identified discrepancies. |

## 2.3 Important Database Relationships

The following relationships describe the main connections between database entities:

| # | Relationship | Description |
|---|---|---|
| 1 | Users – Wallets | Each customer has one wallet. |
| 2 | Users – Payments | A user can perform multiple payments. |
| 3 | Wallets – WalletLedgerEntries | A wallet can have multiple ledger entries. |
| 4 | Wallets – WalletFundings | A wallet can have multiple funding records. |
| 5 | Billers – BillerServices | A biller can provide multiple services. |
| 6 | BillerServices – BillerServiceFields | A service can require multiple input fields. |
| 7 | BillerServices – Payments | A service can be associated with multiple payments. |
| 8 | Payments – PaymentStatusHistory | A payment can have multiple status history records. |
| 9 | Payments – BillerRequests | A payment can generate multiple biller requests. |
| 10 | Payments – BillerCallbackEvents | A payment can be associated with callback events. |
| 11 | Payments – AgentCommissions | A payment may generate an agent commission. |
| 12 | Notifications – NotificationAttempts | A notification can have multiple delivery attempts. |
| 13 | Payments – Notifications | A payment can generate multiple notifications. |
| 14 | SettlementFiles – ReconciliationRuns | A settlement file can be processed through reconciliation runs. |
| 15 | ReconciliationRuns – ReconciliationRecords | A reconciliation run can contain multiple reconciliation records. |

## 2.4 Database Design Considerations

The database design follows these important considerations:

- **Data Integrity:** Primary keys, foreign keys, and constraints maintain valid relationships between records.
- **Financial Accuracy:** Monetary values use appropriate decimal data types instead of floating-point types.
- **Transaction Safety:** Wallet balance updates and related ledger operations must be handled consistently to prevent negative balances and duplicate financial movements.
- **Idempotency:** Unique idempotency keys prevent the same payment request from being processed more than once.
- **Payment History:** PaymentStatusHistory preserves the sequence of payment status changes.
- **Auditability:** Important financial operations are associated with audit records.
- **Duplicate Callback Prevention:** Biller callback events are tracked to prevent duplicate processing.
- **Reconciliation:** Settlement and reconciliation tables support identifying discrepancies between PayLink and external billers.

The database design includes **27 main tables**, covering the major functional areas of the PayLink system.