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
├── PayLink/              # ASP.NET Core API
├── PayLink.Application/  # Application logic
├── PayLink.Domain/       # Domain logic
├── PayLink.Infrastructure/ # Infrastructure and external services
├── PayLink.UnitTests/    # Unit tests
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

Start the application and database:

```bash
docker compose up --build
```

The services will be available at:

| Service    | Address               |
| ---------- | --------------------- |
| API        | http://localhost:8080 |
| SQL Server | localhost:1433        |

The database is configured automatically by Docker Compose.

The application now includes a Payment Processing foundation: bill inquiries and immutable fee quotes, a persisted payment lifecycle and idempotency records, configured fee and commission calculations, principal-based limit and velocity checks, wallet holds, and standardized biller calls. The payment API endpoints, administrator editing of fee rules, scheduled status re-queries, audit/event publishing, agent commission wallet credits, and manual support blocks still require their owning integration contracts.

The API also includes customer registration and account lookup, verification approval, wallet balance and transaction-history reads, simulated card funding, consent-checked agent cash funding, and payment hold/capture/release operations through the `IWalletService` application contract.

Account and wallet routes still need to be bound to the project's authentication and role authorization module before use beyond a trusted local development environment. Agent cash funding requires an active customer consent record.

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
4. Unit tests.

## Project Status

The project is being developed in phases. The account and wallet foundation is implemented; payment processing, biller integrations, the remaining modules, and full authentication/authorization are still in progress.
