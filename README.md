# PayLink

PayLink is a bill-payment and digital-wallet backend developed as a university year-work project.

It allows customers to pay electricity, water, mobile, and internet bills using money stored in their digital wallets. The system communicates with billers, manages payment processing, calculates service fees, and handles failed payments and refunds.

## Technology Stack

- **Backend:** ASP.NET Core (.NET 9)
- **Database:** SQL Server with Entity Framework Core
- **Testing:** xUnit
- **Containerization:** Docker and Docker Compose
- **CI:** GitHub Actions

## Project Structure

```text
PayLink/
├── src/
│   ├── PayLink.Api/              # ASP.NET Core HTTP API
│   ├── PayLink.Application/      # Use cases and contracts
│   ├── PayLink.Domain/           # Business model and rules
│   ├── PayLink.Infrastructure/   # SQL Server and biller adapters
│   └── PayLink.MockBillers/      # Mock biller host
├── tests/                        # Unit, integration, architecture tests
├── frontend/                     # Angular application
├── docs/                         # Requirements, design, operations, Phase 2 map
├── Dockerfile
├── compose.yaml
└── .github/workflows/    # GitHub Actions workflows
```

## Requirements

To run the project locally, install:

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Git

Docker Compose handles the API and database containers.

## Running the Project

Clone the repository:

```bash
git clone <repository-url>
cd PayLink
```

Start the API, SQL Server, and the three-protocol mock-biller host:

```bash
docker compose up --build
```

The services will be available at:

| Service    | Address               |
| ---------- | --------------------- |
| API        | http://localhost:8080 |
| SQL Server | localhost:1433        |
| Mock billers | internal Compose network, port 5224 |

The database is configured automatically by Docker Compose.

The backend includes biller inquiry and immutable quotes, payment lifecycle and idempotency records, configured fee rules, limit and velocity checks, wallet holds, biller adapters, payment history, notifications, support tickets, and reconciliation endpoints. Some capabilities remain intentionally unavailable: agent payments/commission credits, customer refunds, real card funding, password recovery, verification challenges, and real notification delivery. The specific Phase 2 status and code locations are tracked in [the implementation map](docs/phase-2-implementation-map.md).

The API also includes customer registration and account lookup, verification approval, wallet balance and transaction-history reads, simulated card funding, consent-checked agent cash funding, and payment hold/capture/release operations through the `IWalletService` application contract.

Customer accounts now use password hashing and ASP.NET Core bearer tokens. Customer-specific account, wallet, funding and payment routes require authentication and derive the customer identity from the signed-in token; a supplied customer ID cannot grant access to another customer's records. Agent cash funding still requires an active customer consent record.

## Local Angular integration

Start SQL Server and the API from this folder:

```bash
docker compose up --build
```

In another terminal, start the Angular app:

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:3000`. The Angular API base URL is configured in `frontend/src/environments/environment.ts` and defaults to `http://localhost:8080/api`.

Open `http://localhost:3000`, choose **Create Account**, and register with an email address or phone number and a password of at least 8 characters containing a letter and a number. Sign in with the same contact and password. The API returns a one-hour bearer token, which the browser keeps in session storage and sends automatically with protected requests. Closing the browser session signs the customer out. The Development API applies the credentials migration at startup; existing accounts created before this migration have no password and must be registered through an approved recovery process rather than assigned a shared default password.

The UI connects to the API for registration/sign-in, profile and password changes, wallet history, simulated funding, transfers, bill inquiry/payment, notifications, and support tickets. Simulated card funding is not a real payment-provider integration. Database migrations are stored in `src/PayLink.Infrastructure/Persistence/Migrations`; startup applies them only when `Database__MigrateOnStartup=true`. For a reviewed production release that includes a migration, set `DATABASE_MIGRATE_ON_STARTUP=true` on the deployment host, deploy and wait for `/health/ready`, then reset it to `false`. Back up the database and rehearse the migration and rollback plan before production; the new wallet-identifier migration preserves internal wallet UUIDs and backfills each existing wallet with a random unique 16-digit public identifier.

### Run without Docker (Windows LocalDB)

The Development settings use the installed `(localdb)\MSSQLLocalDB` instance and apply the repository's EF Core migrations when the API starts. Open one terminal in `PayLink/` and run:

```powershell
dotnet run --project src/PayLink.Api/PayLink.Api.csproj --launch-profile http
```

In a second terminal:

```powershell
cd frontend
npm run dev
```

The API uses `http://localhost:8080`; the browser UI uses `http://localhost:3000`. This local setup needs SQL Server LocalDB installed. To use another SQL Server, override `ConnectionStrings:DefaultConnection` with an environment variable named `ConnectionStrings__DefaultConnection` before starting the API. Docker Compose continues to use its own SQL Server connection override.

## Stopping the Project

Stop the containers:

```bash
docker compose down
```

To also delete the database volume and its stored data:

```bash
docker compose down -v
```

## Running Tests

Run the unit tests using the .NET CLI:

```bash
dotnet test PayLink.sln --configuration Release
```

## Continuous Integration

GitHub Actions runs automatically on every push and pull request.

The workflow performs:

1. Dependency restoration.
2. Code formatting checks.
3. Solution build.
4. .NET tests with coverage collection and a 70% Domain line-coverage gate.
5. Angular lint, unit tests, and production build.
6. API container image build, published from pushes to `main`.

## Project Status

The project is being developed in phases. Customer password authentication and ownership checks are implemented. Staff identity provisioning, recovery/verification flows, durable notification/reconciliation processing, real provider integrations, and production operations remain in progress. See [the Phase 2 implementation map](docs/phase-2-implementation-map.md) for current evidence and gaps.
