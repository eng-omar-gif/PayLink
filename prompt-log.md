# AI Prompt Log

This file records examples of how AI was used during the development of PayLink.

## 7. Accounts, Wallet, Ledger, and Funding Implementation

**Date:** 2026-12-08
**Author:** Codex with team direction
**Stage:** Phase 2 implementation
**Prompt summary:** Inspect the Phase 2 task, official brief, requirements, diagrams, architecture notes, current solution and conventions before implementing the Accounts, Wallet, Ledger and Funding module; use SQL Server as directed, expose a stable `IWalletService` contract, add persistence, API endpoints and tests, and report actual verification results.
**Result:** Added customer and wallet domain models, ledger-derived balances, idempotent funding and payment holds, account/wallet services, EF Core SQL Server persistence and migration, API endpoints, and xUnit tests. The implementation review identified that authentication/authorization and consent administration are not present in the existing solution and must be integrated before exposing the routes outside trusted development.
**Verdict:** Fixed during review: wallet class names needed aliases because `PayLink.Application.Wallet` shares the domain type name; SQL Server was selected after team direction; test assertions were updated to the xUnit filtering overload. Package restore and test execution could not be verified in this environment, so no passing test result is claimed.

## 1. Understanding the Project

**Prompt:**

"Explain the PayLink project requirements and identify the main responsibilities of the backend system."

**Purpose:** Understand the project scope, required modules, and expected deliverables.

**Result:** Helped clarify the wallet, bill-payment, biller integration, and payment-processing responsibilities.

## 2. Creating the Dockerfile

**Prompt:**

"Create a multi-stage Dockerfile for our ASP.NET Core project targeting .NET 9. The solution contains multiple projects, and the API project is PayLink/PayLink.Api.csproj."

**Purpose:** Containerize the ASP.NET Core API.

**Result:** Created a multi-stage Dockerfile that restores the solution, publishes the API, and runs it using the .NET 9 ASP.NET runtime image.

## 3. Creating Docker Compose

**Prompt:**

"Create a Docker Compose configuration for our .NET 9 API and PostgreSQL database. The API should wait until PostgreSQL is healthy before starting, and the database should use a persistent volume."

**Purpose:** Make it possible to start the API and database together.

**Result:** Created compose.yaml with API and PostgreSQL services, a database health check, environment variables, and persistent storage.

## 4. Correcting the .NET SDK Recommendation

**Initial AI answer:** The initial installation guidance focused on .NET 8.

**Problem:** The project targets .NET 9, so installing only the .NET 8 SDK was not sufficient for building the solution as configured.

**Improved prompt:**

"Our PayLink projects target .NET 9. I currently have the .NET 8 runtime installed but no SDK. Explain exactly which SDK I need to install and how to verify it."

**Correction:** Installed the .NET 9 SDK and verified that the solution could build and run tests.

## 5. Correcting the PowerShell Workflow File Creation

**Initial AI-assisted attempt:** The first attempt to create the GitHub Actions YAML file did not produce the intended file contents. Inspection showed that the PowerShell here-string markers had been written into the file.

**Problem:** The resulting file was not valid GitHub Actions YAML.

**Improved prompt:**

"Give me a complete PowerShell command that writes only the GitHub Actions YAML content into .github/workflows/ci.yml. Explain how to verify that no PowerShell markers are included."

**Correction:** Recreated the file using a PowerShell here-string and checked its contents. The workflow subsequently ran successfully on both a push and a pull request.

## 6. Creating the GitHub Actions Workflow

**Prompt:**

"Create a GitHub Actions workflow for our .NET 9 solution that runs on every push and pull request. It should restore dependencies, check formatting, build the solution, and run the xUnit tests."

**Purpose:** Automate basic quality checks.

**Result:** Created `.github/workflows/ci.yml`. Both the push and pull-request workflow runs completed successfully.

## 8. Payment Processing, Fees, and Fraud Foundation

**Date:** 2026-12-12
**Author:** Codex with team direction
**Stage:** Phase 2 implementation
**Prompt summary:** Inspect the official student brief, requirements, payment and ER diagrams, architecture notes, existing repository, and integration contracts before implementing Omar's payment-processing scope.
**Result:** Added payment and quote domain models, the permitted payment state machine, persistent payment/idempotency/velocity-block mappings and a SQL Server migration, fee strategies and configured fee rules, fraud assessments, quote inquiry and payment orchestration through the existing wallet and biller interfaces, callback outcome handling, and focused domain/service tests. Extended the shared catalog DTO compatibly with biller ID and adapter key so payment routing uses saved catalog configuration.
**Verification:** Release solution build completed with 0 warnings and 0 errors. Full test suite completed with 58 unit tests and 1 integration test passing. Targeted whitespace verification passed for the changed C# files; solution-wide verification reports existing line-ending differences in other files.
**Remaining integration:** Payment API/auth, scheduled unknown-payment re-queries, the cross-module audit/event/outbox contract, an agent commission wallet credit interface, manual account blocks, and atomic daily-limit reservation across concurrent payments are not implemented. Agent-initiated payment requests are rejected until the agent-wallet credit contract exists; do not describe the module as complete.
