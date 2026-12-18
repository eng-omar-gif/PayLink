# PayLink production audit

**Assessment date:** 17 December 2026  
**Scope:** repository source, Angular application, approved requirements, database model/migrations, deployment files and CI workflow. This is a code/configuration audit; it is not a penetration test or a live production certification.

## Executive summary

**Current decision: NO-GO for real users or real money.** The solution has a modular-monolith foundation, SQL Server persistence and authored migrations, ledger-based wallet balances, payment history/idempotency, biller adapters and an Angular client. Customer password sign-in and customer ownership checks have now been implemented and smoke-tested locally, but they are not yet supported by automated API tests or a security review. Staff provisioning, external biller/notification integrations, callback authenticity, and production migration/recovery/TLS remain blockers.

This review blocks TopUpNet callbacks outside Development until provider authentication/replay protection is implemented, makes mock notification delivery opt-in outside Production, and removes personal message data from mock logs. Customer sign-in and ownership enforcement were implemented and smoke-tested; temporary smoke-test accounts were removed. The GitHub deployment job now runs only on an explicit manual dispatch on `main` (and remains subject to GitHub's `production` environment protection).

## Severity-ranked findings

| ID | Severity | Finding / evidence | Remediation or blocker |
|---|---|---|---|
| SEC-01 | High | Customer password registration/login, one-hour bearer tokens and owner checks are now implemented. A local smoke test verified registration, login, `/auth/me`, wrong-password 401 and another-customer wallet 404. Automated security/API tests, token-expiry handling tests and recovery/verification flows remain absent. Older customers have a null password hash after the additive migration. | Add automated authentication/IDOR tests, plan secure password recovery and customer re-enrollment, and complete independent security review. |
| SEC-02 | Critical | TopUpNet callback contained no signature, shared-secret, timestamp or replay authentication. | Callback endpoint now returns 404 outside Development. Production remains blocked until TopUpNet's signed callback contract is implemented and verified with replay/duplicate tests. |
| SEC-03 | High | Bearer authentication is configured, but customer registration is the only role provisioning flow; there is no secure first-admin/support provisioning or role-management workflow. Customer tokens cannot use staff routes. | Add controlled staff provisioning and test admin/support boundaries before enabling staff operations. |
| INT-01 | Critical | Production `appsettings.json` points ElectroCo/AquaCo/TopUpNet to localhost mock-biller paths, has no credentials, and does not provide a production callback trust contract. `UseMockSimulator=false` alone does not make these external providers real. | Supply approved provider sandbox/production endpoints, credentials/certificates, request contracts and public callback URL; verify against each provider. |
| INT-02 | High | Only `MockNotificationProvider` exists. Before this change it was registered unconditionally and returned success after logging the full recipient/body. | Mock registration now requires `Notifications:UseMockProviders=true` and is excluded in Production; otherwise absent-provider handling records undelivered. Implement and validate real SMS/push adapters before launch. |
| DB-01 | High | SQL migrations are embedded as EF migration classes, but production Compose does not run a migration command and the API only migrates on Development startup. A fresh production database will not be initialized by the deployment workflow. | Add reviewed, repeatable migration bundle/job and backup-before-migration procedure; verify it against a production-like database. Never enable auto-migrate in Production. |
| OPS-01 | High | Production Compose publishes plain HTTP port 8080 directly and has no reverse proxy/TLS configuration. | Put the API behind a managed TLS-terminating reverse proxy/load balancer, restrict network access, and verify forwarded headers and HTTPS. |
| OPS-02 | High | SQL Server image config previously selected `Developer`, unsuitable for a licensed production deployment. | Compose now defaults `MSSQL_PID` to `Standard`; operator must provide a valid license/edition or use an approved managed SQL service. |
| OPS-03 | High | No documented verified backup/restore, migration rollback, recovery-point objective, or disaster-recovery test. | Establish storage/retention/encryption and complete a restore rehearsal before production. |
| FE-01 | Medium | Login/registration now use the API, bearer token is held in session storage and protected routes are guarded. Password recovery and account verification are still explicitly unavailable; front-end customer ID is only a routing hint and backend ownership is enforced. | Implement approved recovery/verification workflows; continue to rely on backend claims for authorization. |
| REL-01 | Medium | `/health` always returns Healthy and does not check database/provider readiness. | Split liveness/readiness, check critical dependencies without exposing secrets, and wire container/platform health probes. |
| QA-01 | High | Existing automated tests cover domain rules/adapters and a health endpoint, but not end-to-end authenticated workflows, real DB migration, callback authentication, external providers, performance or full hard-case matrix. Prior local `dotnet test` attempts hung at test-host discovery; no pass is claimed here. | Resolve test runner hang, then run unit/integration/hard-case tests with SQL Server and record coverage. |
| OPS-04 | Medium | CI currently runs backend build/format/tests; workflow did not build the frontend. There are no dependency scanning or static security gates. | Frontend production build added to CI. Add maintained dependency/security scanning and validate Compose; secrets/environment protection still require repository configuration. |

## Requirements traceability (FR-01…FR-29)

Status reflects the full requirement, not the existence of a similarly named type. **PARTIAL** means useful implementation exists but missing security, integration, UI, evidence or required workflow prevents a pass. No item is marked PASS without end-to-end evidence.

| ID | Status | Implementation evidence / gap |
|---|---|---|
| FR-01 | PARTIAL | Registration now stores an ASP.NET PasswordHasher hash and issues a bearer token; newly registered account flow smoke-tested against SQL Server. Existing accounts without hashes need secure recovery/re-enrollment. |
| FR-02 | PARTIAL | Verification level exists; approval workflow and protected admin action are not production-ready. |
| FR-03 | PARTIAL | Ledger balance/history API and Angular display require a bearer token; database-backed smoke test verified the signed-in account. Full history and customer-isolation automated tests remain. |
| FR-04 | PARTIAL | Simulated-card funding exists; real card provider/agent identity and authorization are absent. |
| FR-05 | PARTIAL | Wallet ledger and holds exist with SQL constraints/transactions; hard-case and audit completeness not verified. |
| FR-06 | PARTIAL | Catalog management/controller exists; bearer authentication is configured, but no Admin/Support account provisioning or role assignment is available. |
| FR-07 | PARTIAL | Catalog API and dynamic biller fields are wired to UI; production customer endpoint access remains blocked. |
| FR-08 | PARTIAL | Inquiry and quote/fee flow exists; configured providers point to local mock service, not external billers. |
| FR-09 | PARTIAL | Payment service reserves funds and calls adapters; no production identity/provider integration or full verification. |
| FR-10 | PARTIAL | Idempotency record/fingerprint and unique DB constraints exist; concurrent duplicate hard-case not verified. |
| FR-11 | PARTIAL | Domain payment state machine and history exist; complete transitions are not integration-tested. |
| FR-12 | PARTIAL | Holds and outcome handling exist; release/unknown/failure paths need mandatory hard-case verification. |
| FR-13 | PARTIAL | Timeout/Unknown/re-query concepts exist; required delayed 12-second test not verified. |
| FR-14 | PARTIAL | Callback inbox deduplicates outcomes, but provider authenticity/replay security is not implemented. Endpoint is blocked outside Development until provider's signed contract is available. |
| FR-15 | FAIL | Adapter classes exist, but endpoints are localhost simulator routes; no genuine external integrations verified. |
| FR-16 | PARTIAL | Fee rules use decimal configuration and strategies; boundary/rounding/promotion verification and safe live administration are incomplete. |
| FR-17 | PARTIAL | Consent storage/authorization primitives and commission rule exist; agent identity, UI and end-to-end commission proof absent. |
| FR-18 | PARTIAL | Limits/min/max are configured and checked in domain services; concurrency and boundary tests outstanding. |
| FR-19 | PARTIAL | Velocity settings/records exist; simultaneous-attempt and exact threshold behavior not verified end to end. |
| FR-20 | PARTIAL | Reference lookup and payment state history exist; full authorized support view/audit trail is unavailable. |
| FR-21 | FAIL | No production-ready authenticated support block/unblock workflow. |
| FR-22 | FAIL | SMS/push providers are mock-only; real delivery cannot be claimed. |
| FR-23 | PARTIAL | Retry service now defaults/configures four attempts (initial plus three retries); real provider delivery and persistent retry workflow are not verified. |
| FR-24 | FAIL | Business rules are configuration-based but no protected admin interface to modify them without redeploy. |
| FR-25 | PARTIAL | Financial ledger/state-history records exist; actor attribution and complete admin audit trail not demonstrated. |
| FR-26 | PARTIAL | Reconciliation service and settlement-file reader exist; scheduled job configured, but no operational reporting/UI or verified authoritative-file handling. |
| FR-27 | FAIL | Completed refund approval/reversal workflow is not exposed/verified. |
| FR-28 | FAIL | Admin reporting by biller/fees/commissions/failures not exposed/verified. |
| FR-29 | PARTIAL | Password login, bearer-token protected API routes, route guard and customer ownership enforcement exist; local smoke test passed positive and denied cases. Staff provisioning, recovery, automated authorization tests and full security verification remain. |

## NFR and hard-case summary

| Area | Status | Evidence/gap |
|---|---|---|
| NFR-01 financial integrity | PARTIAL | Decimal money, ledger, SQL transactions and concurrency tokens exist; no passed concurrency/hard-case evidence. |
| NFR-02 provider/API performance | NOT TESTED | No representative external endpoints or measured load test. |
| NFR-03 availability/failure recovery | PARTIAL | Timeouts/retries/background jobs exist; no measured recovery or provider-fault suite. |
| NFR-04 modular extensibility | PARTIAL | Adapter registry and biller catalog exist; the new-biller acceptance case is not verified without modifying other modules. |
| NFR-05 audit/reconciliation | PARTIAL | Ledger, payment history and settlement components exist; complete actor audit and replay evidence lacking. |
| NFR-06 domain coverage >70% | NOT TESTED | Existing tests found, but coverage result is not available; test runner hang prevents a trustworthy claim. |
| NFR-07 access control | PARTIAL | Customer endpoints enforce bearer identity and ownership; admin/support provisioning and the required 100 denied-access automated scenarios remain unimplemented. |

Hard cases HC-1 through HC-8: **NOT VERIFIED end-to-end**. Unit tests for selected state machine, adapters, notification, fraud and reconciliation behavior exist; they do not substitute for the required persistent-store/API scenarios. HC-6 especially remains blocked until callback authentication exists.

## Frontend, database, architecture and configuration

- Architecture: the four .NET projects/layers and DI abstractions are present; no broad redesign is recommended. Controllers contain useful API orchestration, while payment and persistence logic primarily live in Application/Infrastructure.
- Database: SQL Server EF model contains 17 entity sets and five dated migration classes, including the applied credential migration; ledger values use `decimal(18,2)`, foreign keys/indexes/unique constraints and concurrency revision exist. A count of tables in a locally created database is not evidence of production migration safety.
- Frontend: Angular uses API registration/login, session-scoped bearer tokens, a route guard and an auth interceptor. Customer IDs remain routing hints; backend claims enforce access. Password recovery and staff/customer verification flows are not implemented. There is no production hosting container or TLS setup.
- Demo paths: `MockBillerSimulator` is configuration-gated (`UseMockSimulator`); mock notifications are now opt-in and excluded from Production; callback is Development-only until authenticated. Do not turn these switches on in production.
- Configuration: production `appsettings.json` contains LocalDB and localhost provider endpoints as defaults, so deployment overrides are mandatory. Do not use these defaults in a public environment. `.env.example` is a names-only template.
- Staff provisioning, SMS/push adapter, provider credentials, deployment migration tool, TLS ingress, real server/DB and backup storage are absent. Customer credentials are PBKDF2 hashes via ASP.NET Core `PasswordHasher`; access tokens expire after one hour and Data Protection keys must persist across production restarts.

## Remediation plan

1. Implement controlled Admin/Support provisioning, password recovery and account verification; test all customer ownership and staff-role boundaries.
2. Implement verified TopUpNet callback signature, timestamp/replay defense and provider contract tests before enabling endpoint.
3. Replace mock biller URLs with each provider's approved adapter contract and real secret-store configuration; run sandbox verification.
4. Implement real notification providers and reconcile retry count with the stated four total attempts.
5. Build a production migration bundle/job, backup/restore rehearsal and safe rollback plan; keep Production startup non-migrating.
6. Add TLS ingress, readiness/observability, API rate/body limits, structured safe logs, security/dependency checks and approved deploy environment rules.
7. Resolve the test-runner hang, expand test coverage and verify each hard case against SQL Server and the API; then run load and recovery tests.
8. Complete user-facing auth, error/loading states and operational features only when supported by secured API contracts.

## External dependencies / blockers

Production biller credentials and API specifications; signed TopUpNet callback specification; SMS/push accounts; identity-provider decision/secrets; licensed or managed SQL Server; deployment host and restricted network; domain/TLS ingress; secret storage; settlement feed format/ownership; backup storage and retention; GitHub production environment reviewers and deployment secrets.

Related architecture and requirement records: [requirements](../requirements/requirements.md), [architecture](../design/ArchitectureDocument.md), [database model](../../src/PayLink.Infrastructure/Persistence/PayLinkDbContext.cs).
