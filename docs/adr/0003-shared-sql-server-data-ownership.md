# ADR-0003: Shared SQL Server with logical data ownership

- Status: Accepted
- Date: 2026-12-18

## Context

Wallet, payment, catalog, notification, and reconciliation records need relational constraints and migration-managed schema evolution.

## Decision

Use one SQL Server database for the modular monolith. Wallet/ledger/hold records are owned by Wallet, payment/quote/idempotency/history by Payment Processing, catalog by Biller Catalog, and notification/reconciliation records by their respective modules. Application contracts are the supported access path across module boundaries.

## Options and trade-offs

| Option | Benefits | Costs |
|---|---|---|
| Shared database with logical ownership (chosen) | Relational constraints, single deployment, easier atomic wallet writes | Shared schema and deployment require discipline; cross-module access can erode boundaries |
| Database per module | Stronger ownership and independent evolution | Cross-module operations need messages/sagas and operational setup |
| Unowned shared tables | Minimal initial configuration | Unclear ownership, unsafe changes, and difficult auditing |

## Consequences

EF migrations are kept in Infrastructure. Repository contracts should prevent consumers from directly changing another module's data. Database permissions and module-specific schemas are future hardening work.
