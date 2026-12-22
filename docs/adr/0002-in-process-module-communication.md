# ADR-0002: In-process module communication

- Status: Accepted
- Date: 2026-12-18

## Context

The payment workflow coordinates account, wallet, catalog, fee, and biller operations. These operations need explicit contracts and predictable failure handling.

## Decision

Use Application-layer interfaces with direct in-process service calls for synchronous workflows. Payment outcomes publish to an in-process event bus for notification dispatch. Persist payment, callback, and notification state in SQL Server.

## Options and trade-offs

| Option | Benefits | Costs |
|---|---|---|
| Interfaces and direct calls (chosen for core flow) | Straightforward debugging and transaction coordination | Consumers are deployed together; failure isolation is limited |
| Broker for all interactions | Durable asynchronous decoupling | Broker operations, delivery semantics, and cross-service consistency increase complexity |
| Direct concrete dependencies | Less interface wiring | Higher coupling and harder test substitution |

## Consequences

Adapters and application contracts permit focused tests. The current in-process event bus is not durable across process failure and does not satisfy the final event-driven evolution requirement by itself. Broker or durable outbox work remains required for production-grade delivery.
