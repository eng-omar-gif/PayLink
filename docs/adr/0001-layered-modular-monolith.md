# ADR-0001: Layered modular monolith

- Status: Accepted
- Date: 2026-12-18

## Context

PayLink needs clear business boundaries and dependable wallet transactions while the team can run the complete backend locally with modest operational effort.

## Decision

Keep the .NET backend as a modular monolith with API, Application, Domain, and Infrastructure projects. Business capabilities are separated by folders and application contracts; the API composes the implementation through dependency injection.

## Options and trade-offs

| Option | Benefits | Costs |
|---|---|---|
| Layered modular monolith (chosen) | One deployment and database transaction boundary; simple local operation; testable contracts | Shared process and schema require explicit ownership discipline; deployment scales as one unit |
| Microservices | Independent deployment and scaling | Distributed money workflows, messaging, and operations add complexity beyond the current project needs |
| Unlayered monolith | Lowest initial structure | Business and persistence concerns become harder to isolate and test |

## Consequences

The Domain project stays independent of API and Infrastructure. Modules communicate through Application contracts and direct in-process calls. Notifications and Reconciliation currently remain in-process capabilities; this decision does not claim the required Phase 2 event-driven evolution is complete.
