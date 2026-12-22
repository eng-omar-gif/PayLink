# Design pattern catalogue

The entries below map patterns visible in the current code. They document the final code shape and rationale. The original pre-refactor files and exact prompts are not present in the repository, so historical AI before/after claims are not reconstructed.

| Pattern | Problem and use | Code location | Trade-off / review |
|---|---|---|---|
| Adapter | Normalize distinct REST/JSON and XML biller protocols | `src/PayLink.Infrastructure/Integrations/*Adapter.cs`, `IBillerAdapter` | Isolates provider fields and errors; each adapter still needs provider contract tests |
| Strategy | Apply fixed, percentage, and tiered fee calculations | `src/PayLink.Domain/Fees/FeeCalculationStrategies.cs` | Makes fee types independently testable; rule selection and configuration still need boundary tests |
| State | Restrict legal payment lifecycle transitions | `src/PayLink.Domain/Payments/PaymentStateMachine.cs`, `Payment.cs` | Keeps transitions explicit; persisted workflow concurrency still requires integration tests |
| Repository / Unit of Work | Isolate EF persistence and group wallet ledger writes | `src/PayLink.Application/Persistence/PersistenceContracts.cs`, `src/PayLink.Infrastructure/Persistence/WalletRepository.cs` | Enables substitution and atomic wallet operations; repositories currently group multiple account/wallet responsibilities |
| Observer (in-process event bus) | Dispatch payment outcomes to notifications without making notification failure change the payment result | `src/PayLink.Infrastructure/Notifications/PaymentEventBus.cs`, `PaymentEventPublishing.cs` | Decouples runtime calls; the in-memory publication itself is not durable across process failure |

Retrospective review prompt used for this catalogue: “Identify the design pattern implemented in each listed code path, explain the concrete problem it solves, and list its financial-consistency and operational limitations. Do not infer a pattern from a class name alone.” The important limitation is that a pattern-shaped abstraction is not evidence that its end-to-end requirement is complete.
