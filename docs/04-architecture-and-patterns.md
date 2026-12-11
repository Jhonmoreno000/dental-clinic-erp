# Software Architecture, SOLID Principles, and Design Patterns

## 1. Architectural Style: Clean Architecture + Modular Monolith

The system is structured as a **Modular Monolith** enforcing **Clean Architecture** and **Domain-Driven Design (DDD)** boundaries. Each business capability is isolated into a cohesive module with explicit public contracts and private persistence internals.

### 1.1 Bounded Contexts (Modules)

1. **Clinical (`Clinical`)**: Patient EHR, Medical History, Allergies, FDI Odontogram, Periodontogram, Informed Consent, Clinical Encounters, Prescriptions.
2. **Scheduling (`Scheduling`)**: Practitioners, Operatory Chairs, Availability Rules, Appointments.
3. **Billing (`Billing`)**: Procedure Pricing, Invoices, Payments, Insurance Claims.
4. **Inventory (`Inventory`)**: Consumables, Lot/Expiration Stock, Sterilization Autoclave Cycles.
5. **Identity & Audit (`Security`)**: Users, Roles, Permissions, Immutable Audit Trail.

### 1.2 Layer Dependency Rule

Dependencies strictly point inward toward the Domain layer:

```text
Presentation (Web API / HTML5-TS UI)
        |
        v
Application (CQRS Handlers, Validators, DTOs, Ports)
        |
        v
Domain (Entities, Value Objects, Aggregates, Domain Events, Policies)
        ^
        |
Infrastructure (EF Core / PostgreSQL, Crypto, Storage, Email/SMS)
```

- **Domain Layer**: Zero external framework dependencies. Contains pure business invariants (e.g., an encounter cannot be signed without informed consent for invasive procedures).
- **Application Layer**: Orchestrates use cases via CQRS commands and queries, defining repository and service interfaces (ports).
- **Infrastructure Layer**: Implements ports defined by the Application layer (adapters).
- **Presentation Layer**: Thin REST API controllers and semantic HTML5/CSS3/TypeScript views.

## 2. SOLID Principles in Practice

| Principle | Concrete Application in Dental Clinic ERP |
| :--- | :--- |
| **Single Responsibility (SRP)** | `CreateAppointmentCommandHandler` orchestrates scheduling only; `AppointmentConflictPolicy` evaluates slot collisions; `AuditLogInterceptor` records persistence telemetry. |
| **Open/Closed (OCP)** | `IInvoicePricingStrategy` allows adding new insurance co-pay or discount rules without modifying `InvoiceAggregate` core calculation logic. |
| **Liskov Substitution (LSP)** | Any `IStorageProvider` implementation (local encrypted volume, S3-compatible object store) can substitute seamlessly for radiograph storage without altering callers. |
| **Interface Segregation (ISP)** | Split `IPatientReadRepository` (lightweight Dapper projections) from `IPatientWriteRepository` (full aggregate tracking), preventing query handlers from depending on mutation contracts. |
| **Dependency Inversion (DIP)** | Application use cases depend on abstractions (`IUnitOfWork`, `IEncryptionService`, `ISterilizationValidator`) rather than concrete PostgreSQL or KMS SDK classes. |

## 3. Enterprise and GoF Design Patterns

- **Aggregate Root & Repository**: `TreatmentPlan`, `ClinicalEncounter`, `Invoice`, and `Appointment` act as aggregate roots guaranteeing transactional consistency.
- **Unit of Work + Outbox Pattern**: Domain events (e.g., `ProcedureCompletedDomainEvent`) are persisted in the same PostgreSQL transaction as the aggregate and dispatched asynchronously to update billing and inventory.
- **CQRS (Command Query Responsibility Segregation)**: Commands mutate state through EF Core aggregates; complex read views (daily schedule, odontogram history, financial reports) use optimized read-only SQL/Dapper projections.
- **Strategy Pattern**: Specialty-specific validation rules (e.g., endodontic canal count validation, orthodontic appliance tracking) and billing discount/insurance rules.
- **State Pattern / Explicit State Machine**: Appointment lifecycle (`Scheduled -> Confirmed -> CheckedIn -> InProgress -> Completed`) and Invoice lifecycle (`Draft -> Issued -> PartiallyPaid -> Paid -> Voided`).
- **Factory Method**: `ConsentDocumentFactory` generates procedure-specific informed consent templates populated with patient and practitioner metadata.

## 4. Architecture Decision Records (ADRs)

### ADR-001: Modular Monolith over Microservices

- **Context**: A dental clinic ERP requires strict ACID transactions across clinical charting, inventory deduction, and invoicing, operated by a lean engineering team.
- **Decision**: Adopt a Modular Monolith with schema-level isolation in PostgreSQL (`clinical`, `scheduling`, `billing`, `inventory`, `security`).
- **Consequences**: Eliminates distributed transaction complexity while preserving clean module boundaries for future extraction if required.

### ADR-002: Versioned Immutable Odontogram Snapshots

- **Context**: Legal and clinical auditing requires knowing the exact tooth state at any historical point in time.
- **Decision**: Store odontogram updates as append-only versioned snapshots linked to `ClinicalEncounter`, never overwriting prior clinical states.
- **Consequences**: Guarantees full clinical traceability and simplifies legal/audit reconstruction.
