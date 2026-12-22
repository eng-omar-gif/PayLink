# Architecture quality and deployment comparison

## Performance, availability, and modifiability

The modular monolith avoids internal network calls for the synchronous payment and wallet path. SQL Server indexes, decimal columns, unique idempotency/hold constraints, and wallet revision concurrency checks support correctness. No representative load result is checked in, so the assignment target of 100 payments per second for 60 seconds remains unverified. External biller calls and SQL transaction contention are the likely bottlenecks and need a measured load test with the actual compose stack.

The API and database are separate containers with health checks. A biller timeout is bounded and uncertain payments retain their hold. Unknown outcomes now have a persisted bounded requery schedule; a process outage can resume from `NextStatusRequeryAt`. Notification outcomes use a durable database record, but the in-process event bus is not durable: a crash between payment commit and event handling can delay or lose a notification. Broker/outbox delivery, backup/restore rehearsal, and production provider availability remain operational work.

Adapter contracts and catalog `AdapterKey` selection make protocol code easier to isolate. ElectroCo's v2 field names, piaster conversion, and HMAC signing are encapsulated in `ElectroCoAdapter`. The separate mock-biller host supports local contract testing. A true HC-8 demonstration still needs a new adapter plus configuration and regression evidence. Shared SQL Server ownership and broad infrastructure registrations remain coupling risks.

## Deployment comparison

| Option | Cost | Scaling | Main risks |
|---|---|---|---|
| Local Docker Compose (current) | Lowest direct cost; uses developer hardware | Scale limited to one host and local disk/volume capacity | Host failure, manual backup, local secrets, limited availability |
| Cloud virtual machine + Compose | VM, disk, SQL licensing/hosting, network and backup costs | Vertical scaling is simple; horizontal scaling is mostly manual | OS patching, host recovery, single-node availability unless extra infrastructure is added |
| Managed container service + managed SQL | Higher baseline and managed-service charges | Easier replica scaling and managed database capacity | More configuration/IAM/network complexity, provider dependence, and cost variability |

No prices are quoted because region, SQL licensing, cloud provider, instance sizes, and traffic are not specified. A deployment decision needs a dated provider estimate and a recovery objective.
