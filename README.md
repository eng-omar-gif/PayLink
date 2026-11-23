# PayLink

PayLink is a bill-payment and digital-wallet backend developed as a university year-work project.

It allows customers to pay electricity, water, mobile, and internet bills using money stored in their digital wallets. The system communicates with billers, manages payment processing, calculates service fees, and handles failed payments and refunds.

## Technology Stack

- **Backend:** ASP.NET Core (.NET 9)
- **Database:** PostgreSQL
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
| PostgreSQL | localhost:5432        |

The database is configured automatically by Docker Compose.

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

The project is being developed in phases. The current setup provides the API and PostgreSQL development environment, along with the initial CI pipeline. Additional payment features and integrations are part of the ongoing development.
