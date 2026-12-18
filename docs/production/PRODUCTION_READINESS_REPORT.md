# PayLink production readiness report

**Assessment date:** 17 December 2026  
**Recommendation: NO-GO for external production deployment.** This project is not currently safe or complete for real customers, real billers, or real money. Deployment preparation is possible after the blockers below are addressed and verified.

## Results

| Check | Status | Result |
|---|---|---|
| Requirements | FAIL | 0 of 20 Must requirements are verified fully end to end (0%). Formula: fully verified Must FRs / 20 Must FRs. Partial implementation does not count as a pass. This score is not a substitute for the Critical/High findings. |
| Backend solution build | PASS | `dotnet build PayLink.sln --configuration Release --no-restore -m:1 /p:UseSharedCompilation=false` succeeded: 0 warnings, 0 errors, including API, mock billers, unit tests and integration tests. |
| Frontend production build | PASS | `npm run build` completed; Angular generated browser/server bundles and prerendered 10 static routes. |
| Frontend unit test | PASS | `npm test -- --watch=false`: 1 test file, 1 test passed. This is only the current small UI test suite. |
| Frontend lint | PASS | `npx eslint src/app` completed with exit code 0. |
| .NET unit/integration tests | NOT TESTED / BLOCKED | Filtered `dotnet test ... --filter FullyQualifiedName~MoneyTests` stopped after “A total of 1 test files matched”; it produced no test results and was interrupted. No pass is claimed. |
| Authentication smoke check | PASS | API ran against LocalDB; additive credential migration applied. Registration, login, `/auth/me`, wrong-password 401, and another customer's wallet 404 verified. |
| Domain coverage target (>70%) | NOT TESTED | No trustworthy coverage report available. |
| Hard cases HC-1…HC-8 | NOT TESTED end to end | Selected unit tests exist; mandatory persistent-store/API cases are not proven. |
| Security | FAIL | Customer authentication and ownership controls exist and passed smoke checks. Critical TopUpNet callback authenticity remains unresolved; staff provisioning, external providers and independent security testing are absent. |
| Database | PARTIAL | SQL Server model and five EF migration classes exist; credential migration applied locally. Safe production migration job and recovery/restore rehearsal do not. |
| Docker | PARTIAL / NOT TESTED | Production Compose corrected to default to licensed `Standard`; Docker daemon was unavailable in the earlier local attempt, so image/container startup remains unverified. |
| API | PARTIAL | Customer auth endpoints, password hashing, one-hour bearer tokens, ownership checks and request limits exist. Staff provisioning is missing; `/health` does not check readiness. |
| Frontend | PARTIAL | Sign-up/sign-in use the API; tokens live in browser session storage; protected routes and authenticated requests are wired. Recovery and verification flows are unavailable. |
| Performance | NOT TESTED | No measured load, latency, concurrency, or recovery result. |
| CI/CD | PARTIAL | Workflow now builds the frontend and deployment requires manual dispatch on `main` plus configured GitHub `production` environment. Workflow execution/environment protection were not verified. |
| Production configuration | FAIL | LocalDB/localhost endpoint defaults, missing provider credentials, no migration job, TLS ingress, backup/restore or operational secrets. |

## Changes made in this preparation

- TopUpNet callback now returns 404 outside Development until callback authentication and replay defense are implemented.
- Mock notifications now require explicit `Notifications:UseMockProviders=true` and are not registered in Production. When no provider exists, notification delivery follows the existing undelivered path rather than returning a fake success.
- Mock notification logs no longer include recipient contact details or message content.
- Notification retry defaults now match the requirement: one initial attempt plus three retries.
- Frontend production build was added to CI.
- Production deployment workflow is restricted to an explicit `workflow_dispatch` on `main`, subject to GitHub environment protections.
- Production SQL Compose no longer hardcodes the Developer edition; `MSSQL_PID` defaults to licensed Standard and can be set to an allowed licensed edition.
- Added `deploy/.env.example` with variable names and deliberately blank provider credentials.
- Added customer password hashes, registration/login/`me` endpoints, one-hour bearer tokens, and an additive `PasswordHash` migration.
- Protected customer API routes with bearer authentication and enforced customer ownership; payment requests take the customer ID from the authenticated identity.
- Connected Angular sign-up/sign-in, session token handling, bearer interceptor and route guards.
- Persisted Data Protection keys in a production Compose volume so tokens remain valid through API container restarts.

## Remaining Critical/High findings

1. Add approved password recovery/customer verification and controlled admin/support identity provisioning. Accounts created before the credential migration have no password hash and need an approved recovery or re-enrollment process.
2. Implement and test signed TopUpNet callback verification and replay protection before enabling production callbacks.
3. Supply approved ElectroCo/AquaCo/TopUpNet production/sandbox endpoints and credentials; current configured URLs target localhost mocks.
4. Implement real SMS/push providers and verify initial + three retries against provider failures.
5. Provide a reviewed migration job, backup-before-migration process, tested rollback/recovery and verified restore.
6. Add TLS ingress/network restrictions, readiness probes, useful safe observability, request-size limits and security/dependency checks. Configure trusted proxy IP handling for the auth rate limit before production.
7. Fix the test-host discovery hang, then run full tests, >70% domain coverage, all eight hard cases, migration tests and measured load/recovery tests.
8. Add automated auth/IDOR tests and independently review the bearer-token and ownership implementation before real customer data is enabled.

## External deployment prerequisites

- Admin/support identity provisioning and approved password recovery/verification design.
- Biller contracts, sandbox/production credentials, signing keys/certificates and callback URL.
- SMS/push provider accounts and credentials.
- Licensed or managed SQL Server, secret manager, restricted host/network and TLS-enabled domain/reverse proxy.
- Settlement feed format and secure storage; encrypted backup destination and retention policy.
- GitHub `production` environment reviewers and deploy secrets (`DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`), plus SSH host-key pinning.
- Successful workflow run, database migration/restore rehearsal, security review and post-deployment smoke checks.

No external deployment was executed. Do not deploy the current build to a public server. Full finding details and FR matrix are in [PRODUCTION_AUDIT.md](PRODUCTION_AUDIT.md).
