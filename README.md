<div align="center">

# SAHL

**Your bills. One simple payment.**

A digital wallet and bill-payment application that makes everyday payments clear, trackable and straightforward.

![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Status](https://img.shields.io/badge/status-demonstration-orange)

[Quick start](#quick-start) · [Architecture](#architecture) · [Testing](#build-and-quality-checks) · [Documentation](#documentation)

</div>

> [!WARNING]
> SAHL is a **development and demonstration project**, not a live financial service. Wallet funding and biller interactions are simulated, and it is not approved for handling real customer funds.

---

## Table of contents

- [Overview](#overview)
- [Features](#features)
- [Technology stack](#technology-stack)
- [Architecture](#architecture)
- [Repository layout](#repository-layout)
- [Quick start](#quick-start)
- [Running the API without Docker](#running-the-api-without-docker-windows)
- [Build and quality checks](#build-and-quality-checks)
- [Project status](#project-status)
- [Documentation](#documentation)
- [License](#license)

## Overview

With SAHL, customers can manage a wallet, review activity, inquire about supported bills and follow a payment from request to recorded outcome. The project pairs an Angular web application with an ASP.NET Core API and a modular .NET backend, and ships with a complete local demonstration environment.

> [!NOTE]
> The product is called **SAHL** in the user interface. `PayLink` remains the solution, service and project name in the backend code.

## Features

| Capability | Description |
| --- | --- |
| **Customer accounts** | Registration, sign-in, profile access and password changes with bearer-token authentication |
| **Wallet** | Available and held balances, activity, transaction history and transfer flows |
| **Bill payments** | Service browsing, bill inquiry, fee and total review, and payment submission |
| **Payment safeguards** | Payment references, idempotency support, lifecycle handling, wallet holds and recorded outcomes |
| **Funding (simulated)** | Card funding and consent-checked agent cash funding |
| **Customer support** | Notifications, support tickets and payment details |
| **Operations** | Admin workspace for operational views and reconciliation data |
| **Mock billers** | Local ElectroCo, AquaCo and TopUpNet services for testing integrations without live providers |

## Technology stack

| Layer | Technology |
| --- | --- |
| Web application | Angular 21, TypeScript, Angular Material, Tailwind CSS |
| HTTP API | ASP.NET Core on .NET 9 |
| Data access | Entity Framework Core, SQL Server |
| Biller simulation | ASP.NET Core mock-biller host |
| Testing | xUnit; Angular test, lint and build scripts |
| Local orchestration | Docker Compose |

## Architecture

The backend is a **layered modular monolith**, and the Angular application communicates with it over HTTP.

```mermaid
flowchart LR
    Web[Angular web app] -->|HTTP| Api[PayLink.Api]
    Api --> App[PayLink.Application]
    App --> Domain[PayLink.Domain]
    Infra[PayLink.Infrastructure] -.implements.-> App
    Infra --> Db[(SQL Server)]
    Infra --> Billers[Mock billers]
```

| Project | Responsibility |
| --- | --- |
| `PayLink.Api` | Receives HTTP requests; handles authentication and health endpoints |
| `PayLink.Application` | Coordinates use cases and defines service contracts |
| `PayLink.Domain` | Owns the domain model and business rules |
| `PayLink.Infrastructure` | Implements persistence and provider-facing adapters |
| `PayLink.MockBillers` | Provides local biller integrations for development and demonstration |

Database schema changes are managed as EF Core migrations in `src/PayLink.Infrastructure/Persistence/Migrations`. The local Compose setup applies them on startup. Production migration and rollback procedures require a separately reviewed deployment process.

## Repository layout

```text
PayLink/
├── src/
│   ├── PayLink.Api/              # HTTP API, authentication, health endpoints
│   ├── PayLink.Application/      # Use cases and service contracts
│   ├── PayLink.Domain/           # Domain model and business rules
│   ├── PayLink.Infrastructure/   # EF Core persistence and external adapters
│   └── PayLink.MockBillers/      # Simulated biller host
├── frontend/                     # SAHL Angular application
├── tests/
│   ├── PayLink.UnitTests/
│   ├── PayLink.IntegrationTests/
│   └── PayLink.ArchitectureTests/
├── docs/                         # Requirements, architecture, decisions, audits
├── compose.yaml                  # API, SQL Server and mock billers
├── Dockerfile                    # API container
└── PayLink.sln                   # .NET solution
```

## Quick start

### Prerequisites

| Tool | Required for |
| --- | --- |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) with Compose | API, database and mock billers |
| [Node.js](https://nodejs.org/) (compatible with the frontend toolchain) | Web application |
| [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) | Optional: running or building the API outside Docker |

### 1. Start the backend

From the repository root:

```bash
docker compose up --build
```

The first run builds the local images and initializes the development database. The API applies configured development migrations at startup.

| Component | Address |
| --- | --- |
| API | `http://localhost:8080` |
| Readiness check | `http://localhost:8080/health/ready` |
| SQL Server | `localhost:1433` |
| Mock billers | Internal Compose network, port `5224` |

### 2. Start the web application

In a second terminal:

```bash
cd frontend
npm install
npm run dev
```

Open [http://localhost:3000](http://localhost:3000). The API base URL defaults to `http://localhost:8080/api` and is set in `frontend/src/environments/environment.ts`.

### 3. Create an account

Register from the sign-in screen, then sign in with the same contact and password.

- Passwords need at least eight characters, including a letter and a number.
- The API issues a one-hour bearer token, which the browser stores for the current session and attaches to protected requests.
- Signing out or ending the browser session clears the customer session.

### Stopping the environment

```bash
docker compose down       # Stop containers, keep the database volume
docker compose down -v    # Stop containers and delete local SQL Server data
```

## Running the API without Docker (Windows)

The Development configuration uses the `(localdb)\MSSQLLocalDB` instance. Install SQL Server LocalDB, then run from the repository root:

```powershell
dotnet run --project src/PayLink.Api/PayLink.Api.csproj --launch-profile http
```

Start the web application as described in [step 2](#2-start-the-web-application). The API listens on port `8080` and the web app on port `3000`. To use a different SQL Server, set the `ConnectionStrings__DefaultConnection` environment variable for the API.

## Build and quality checks

**Backend** (from the repository root):

```bash
dotnet test PayLink.sln --configuration Release
```

**Frontend** (from `frontend/`):

```bash
npm run lint
npm test -- --watch=false
npm run build
```

## Project status

SAHL is **not ready for public production deployment or real-money use**. External biller credentials, real payment processing, real notification delivery and a production operations setup are not provided as live services.

Customer authentication and ownership checks are implemented. The remaining production readiness work includes:

- [ ] Staff identity provisioning
- [ ] Approved account recovery and verification flows
- [ ] Verified callback security and replay defenses
- [ ] Live provider integrations
- [ ] Operational monitoring
- [ ] Secure production configuration
- [ ] End-to-end validation of financial and failure scenarios

See the [production readiness report](docs/production/PRODUCTION_READINESS_REPORT.md) and [production audit](docs/production/PRODUCTION_AUDIT.md) for the current assessment.

## Documentation

| Document | Contents |
| --- | --- |
| [Requirements](docs/requirements/requirements.md) | Product requirements |
| [Architecture document](docs/design/ArchitectureDocument.md) | System design |
| [Quality and deployment](docs/design/architecture-quality-and-deployment.md) | Architecture quality and deployment |
| [Decision records](docs/adr/) | Architecture decisions (ADRs) |

## License

No license file is currently included in this repository. Contact the project owner before redistributing or using the code beyond the permissions that apply to your copy.
