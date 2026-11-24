# PayLink – Software Architecture Document

## 1. Introduction

### 1.1 Purpose

This document describes the selected software architecture for PayLink, a digital wallet and bill payment platform. It defines the system's architectural style, internal structure, modules, layers, communication mechanisms, data organization, and deployment approach.

The purpose is to provide a clear architectural foundation that guides system implementation, supports maintainability, and ensures that the system satisfies its functional and non-functional requirements.

### 1.2 Scope

PayLink enables users to manage digital wallets, browse available biller services, pay bills, and track payment transactions.

The architecture covers:
- The Angular frontend application.
- The ASP.NET Core Web API backend.
- The internal business modules.
- The SQL Server database.
- Integration with external biller systems.
- Cross-cutting concerns such as security, logging, and auditing.

## 2. Selected Architecture

### 2.1 Architectural Style

PayLink adopts a **Modular Monolith architecture combined with a Four-Layer Architecture**.

The Modular Monolith approach organizes the backend into independent business modules within a single deployable application. Each module is responsible for a specific business capability and exposes clearly defined interfaces for interaction with other modules.

The Four-Layer Architecture separates the system into Presentation, Application, Domain, and Infrastructure layers. Each layer has distinct responsibilities, helping maintain separation of concerns and reducing unnecessary dependencies.

### 2.2 Why This Architecture Was Selected

The selected architecture provides several benefits:

1. **Modularity:** Business capabilities are divided into well-defined modules, making the system easier to understand and maintain.
2. **Simplicity:** A single backend application is easier to develop, test, deploy, and operate than a distributed microservices system.
3. **Separation of Concerns:** The four layers separate API handling, application workflows, business rules, and technical implementations.
4. **Maintainability:** Changes within one module can be managed without unnecessarily affecting unrelated modules.
5. **Controlled Communication:** Interfaces define how modules interact, reducing direct dependencies between their internal implementations.
6. **Future Scalability:** The modular structure provides a foundation for evolving selected modules into independent services if future requirements justify it.

### 2.3 Architectural Overview

The system consists of three main parts:

- **Frontend:** Angular application responsible for the user interface and communication with the backend API.
- **Backend:** ASP.NET Core Web API implemented as a Modular Monolith containing the business modules and four architectural layers.
- **Database:** SQL Server used for persistent data storage, accessed through Entity Framework Core.

The backend is deployed as one application while maintaining logical separation between its internal modules.

## 3. Four-Layer Architecture

### 3.1 Presentation Layer

**Responsibility:**

The Presentation Layer provides the entry point for external requests and exposes the backend functionality through RESTful API endpoints.

**Main Components:**
- ASP.NET Core Controllers or API endpoints.
- Request and response models.
- API-level validation.
- Authentication and authorization integration.
- HTTP status code and response handling.

**Responsibilities:**
- Receive HTTP requests from the Angular frontend.
- Validate incoming request structures.
- Pass requests to the appropriate Application Layer services.
- Return appropriate HTTP responses.
- Avoid implementing core business rules directly inside controllers.

### 3.2 Application Layer

**Responsibility:**

The Application Layer coordinates application workflows and implements use cases by interacting with domain objects and other modules through their exposed interfaces.

**Main Components:**
- Application Services.
- Use Case Handlers.
- Data Transfer Objects (DTOs).
- Application Interfaces.
- Workflow Coordination.

**Responsibilities:**
- Coordinate business operations.
- Manage interactions between modules.
- Invoke domain operations.
- Coordinate persistence through defined abstractions.
- Handle application-level transaction workflows.
- Ensure that application use cases follow the required business processes.

For example, the Pay Bill use case coordinates fraud checks, wallet fund reservation, payment processing, and biller integration.

### 3.3 Domain Layer

**Responsibility:**

The Domain Layer contains the core business concepts, rules, and logic of the PayLink system.

**Main Components:**
- Domain Entities.
- Value Objects.
- Domain Services.
- Business Rules.
- Domain Interfaces.
- Domain Events, if required by future implementation.

**Responsibilities:**
- Represent core business concepts.
- Enforce business invariants.
- Define valid state transitions.
- Protect the system from invalid business operations.
- Keep business logic independent of external technologies.

Examples include:
- Wallet balance and transaction rules.
- Payment lifecycle rules.
- Fee calculation rules.
- Payment status transition restrictions.
- Fraud-related business constraints.

The payment state machine rules defined in BR-16 belong to the domain logic.

### 3.4 Infrastructure Layer

**Responsibility:**

The Infrastructure Layer provides the technical implementations required by the Application and Domain Layers.

**Main Components:**
- Entity Framework Core.
- SQL Server Database Context.
- Repository Implementations, where appropriate.
- External Biller API Clients.
- File Processing Services.
- Notification Delivery Implementations.
- Technical Logging Implementations.

**Responsibilities:**
- Implement data persistence.
- Communicate with SQL Server.
- Implement interfaces defined by inner layers.
- Integrate with external biller systems.
- Handle technical communication and infrastructure concerns.

The Infrastructure Layer contains implementation details and should not own core business rules.

### 3.5 Dependency Direction

The architecture follows the Dependency Inversion Principle.

- The Presentation Layer depends on Application Layer contracts.
- The Application Layer depends on Domain logic and abstractions.
- The Domain Layer remains independent of infrastructure and presentation technologies.
- The Infrastructure Layer implements interfaces defined by the inner layers.
- Dependency injection is used to connect implementations to their corresponding interfaces at application startup.

The system avoids allowing the Domain Layer to depend directly on Entity Framework Core, SQL Server, Angular, or external API implementations.

## 4. Modular Monolith Structure

### 4.1 Module Organization

The backend is organized by business module rather than placing all components of the same layer in a single global folder.

Each module maintains its own responsibilities and internal components while following the same four-layer architectural principles.

A module may contain:
- API endpoints or controllers.
- Application services and use cases.
- Domain entities and business rules.
- Infrastructure implementations.

Modules expose only the interfaces and operations required by other modules. Their internal implementation details remain encapsulated.

### 4.2 Main System Modules

#### 1. Accounts & Wallet Module

**Responsibility:**

Manages user accounts and digital wallets.

**Main Functions:**
- Manage wallet information.
- Retrieve wallet balances.
- Reserve funds for payments.
- Release reserved funds.
- Record wallet financial movements.
- Maintain wallet transaction history.

#### 2. Biller Catalog Module

**Responsibility:**

Manages the available billers and their services.

**Main Functions:**
- Maintain biller information.
- Manage biller services.
- Define required service fields.
- Provide available services to users.
- Retrieve biller service configuration.

#### 3. Payment Processing Module

**Responsibility:**

Coordinates the complete bill payment lifecycle.

**Main Functions:**
- Initiate payment requests.
- Validate payment quotes.
- Coordinate payment execution.
- Manage payment statuses.
- Enforce valid payment state transitions.
- Track payment history.
- Handle uncertain payment outcomes.

#### 4. Biller Integration Module

**Responsibility:**

Handles communication between PayLink and external biller systems.

**Main Functions:**
- Send payment requests to billers.
- Process biller responses.
- Receive asynchronous callbacks.
- Perform payment status inquiries.
- Normalize external biller responses.

#### 5. Fees & Commissions Module

**Responsibility:**

Manages fees, promotions, and commission calculations.

**Main Functions:**
- Calculate transaction fees.
- Apply configured fee rules.
- Apply eligible promotions.
- Calculate agent commissions.
- Provide payment cost information.

#### 6. Fraud Checks Module

**Responsibility:**

Evaluates payment requests against security and transaction risk rules.

**Main Functions:**
- Check blocked accounts.
- Validate transaction limits.
- Apply daily exposure rules.
- Evaluate transaction velocity.
- Reject suspicious or invalid payment attempts.

#### 7. Notifications Module

**Responsibility:**

Manages communication with users about important system events.

**Main Functions:**
- Generate payment notifications.
- Send notifications through supported channels.
- Track notification delivery attempts.
- Prevent duplicate notifications where required.

#### 8. Reconciliation Module

**Responsibility:**

Compares PayLink payment records with external biller settlement information.

**Main Functions:**
- Process settlement files.
- Validate settlement file completeness.
- Compare internal and external transaction records.
- Identify discrepancies.
- Update payment outcomes when authoritative reconciliation evidence is available.

### 4.3 Cross-Cutting Concerns

Audit Logging is implemented as a cross-cutting concern rather than an independent main business module.

It supports multiple modules by recording important system activities and business events.

Other cross-cutting concerns include:
- Authentication and authorization.
- Input validation.
- Error handling.
- Logging and monitoring.
- Idempotency.
- Transaction management.

These concerns are implemented through shared infrastructure or application mechanisms without weakening module boundaries.

## 5. Module Communication

### 5.1 Communication Approach

PayLink uses **Interfaces and Direct Service Calls** for communication between internal modules.

Modules do not directly access the private implementation details of other modules. Instead, they interact through explicitly defined contracts.

The module that provides a business capability exposes an interface, while the consuming module depends on that interface.

Dependency injection is used to register and resolve the required implementations.

### 5.2 Example: Bill Payment Workflow

When a user initiates a bill payment, the Payment Processing Module coordinates the workflow through the required module interfaces.

The general interaction is:

1. The Presentation Layer receives the payment request.
2. The Payment Processing Module validates the payment request and quote.
3. The Fraud Checks Module evaluates the payment against applicable rules.
4. The Fees & Commissions Module provides the applicable fee information.
5. The Accounts & Wallet Module reserves the required funds.
6. The Payment Processing Module coordinates the payment lifecycle.
7. The Biller Integration Module sends the payment request to the external biller.
8. The Notifications Module is used to communicate the payment outcome to the user.
9. The Reconciliation Module can later verify the transaction against settlement information.

The actual execution order depends on the payment workflow and the applicable business rules.

### 5.3 Communication Rules

The following rules guide communication between modules:

- Modules must communicate through defined interfaces.
- Direct access to another module's internal implementation is not allowed.
- Modules should expose only the operations required by other modules.
- Business rules must remain within the module responsible for them.
- Database access must follow the module's data ownership boundaries.
- Shared technical functionality must not introduce unnecessary business dependencies.

## 6. Data Architecture

### 6.1 Database Technology

PayLink uses Microsoft SQL Server as its relational database management system.

Entity Framework Core is used as the Object-Relational Mapper (ORM) for database access and persistence.

### 6.2 Data Organization

The system uses a shared SQL Server database for the Modular Monolith.

However, database entities and tables are logically organized according to their owning business modules.

Each module is responsible for managing its own business data and enforcing the relevant data access rules.

Other modules should access this data through the owning module's exposed interfaces instead of directly modifying its tables.

### 6.3 Data Integrity

The database design supports:
- Primary and foreign key constraints.
- Data consistency.
- Transaction management.
- Unique constraints where required.
- Financial transaction traceability.
- Referential integrity.

Financial operations must be recorded through the appropriate wallet and ledger mechanisms to maintain an auditable transaction history.

## 7. External System Integration

### 7.1 Biller Integration

PayLink communicates with external biller systems through the Biller Integration Module.

This module isolates external API communication from the core payment business logic.

It is responsible for:
- Sending bill payment requests.
- Handling biller responses.
- Processing asynchronous callbacks.
- Performing payment status inquiries.
- Normalizing external communication results.

### 7.2 Integration Reliability

Because external billers may respond asynchronously or experience temporary failures, the architecture supports handling uncertain payment outcomes.

For example:
- A payment may enter the `Unknown` state when no final response is received within the defined timeout.
- Held funds remain reserved while the outcome is uncertain.
- Status inquiries use the original payment reference.
- Reconciliation can provide authoritative evidence about the final outcome.

The Payment Processing Module remains responsible for enforcing the permitted payment state transitions.

## 8. Security and Cross-Cutting Concerns

The architecture addresses security and operational requirements through shared mechanisms.

### 8.1 Authentication and Authorization

The system must authenticate users and ensure that operations are performed only by authorized actors.

Authorization checks must protect sensitive operations such as wallet access and payment execution.

### 8.2 Audit Logging

Important business operations and security-related events must be recorded for traceability and investigation.

Audit records should capture relevant operation details without unnecessarily exposing sensitive information.

### 8.3 Error Handling

The system uses consistent error handling to ensure that failures are communicated appropriately and do not result in invalid business state changes.

### 8.4 Idempotency

Payment-related operations must support idempotency to prevent duplicate processing and unintended financial movements.

### 8.5 Financial Consistency

Wallet operations, payment status changes, and ledger entries must maintain financial consistency.

Operations that require multiple related database changes should use appropriate transaction boundaries and recovery mechanisms.

## 9. Deployment Architecture

### 9.1 Deployment Model

PayLink follows a single-backend deployment model.

The Angular frontend and ASP.NET Core Web API are separate application components, while the backend business modules are deployed together as one application.

The backend uses a shared SQL Server database.

### 9.2 Deployment Components

The deployment environment contains:

1. **Angular Frontend:** Provides the user interface.
2. **ASP.NET Core Web API:** Hosts all backend business modules.
3. **SQL Server:** Stores persistent application data.
4. **External Biller Systems:** Provide external bill payment services.

The backend modules are not deployed as independent services.

### 9.3 Deployment Benefits

This deployment model provides:
- Simpler deployment and configuration.
- Lower operational complexity.
- Easier debugging and testing.
- Reduced internal network communication overhead.
- Centralized backend monitoring.

## 10. Architecture Constraints and Considerations

The selected architecture introduces several considerations:

- All backend modules share the same application deployment lifecycle.
- A failure in the backend application may affect multiple business modules.
- Module boundaries must be enforced through code organization and interfaces.
- Shared database usage requires clear ownership and controlled data access.
- Direct service calls should not create circular module dependencies.
- External biller failures must be handled without compromising financial consistency.

Although the architecture allows future evolution toward distributed services, such a transition should only be considered when justified by scalability, deployment, or organizational requirements.

## 11. Conclusion

PayLink adopts a Modular Monolith architecture supported by a Four-Layer Architecture to provide a structured, maintainable, and reliable foundation for its digital wallet and bill payment capabilities.

The modular structure separates business responsibilities, while the four layers establish clear boundaries between API handling, application workflows, business rules, and technical implementations.

Communication through interfaces and direct service calls helps reduce coupling and preserves module encapsulation.

This architecture provides an appropriate balance between implementation simplicity, maintainability, and future extensibility.