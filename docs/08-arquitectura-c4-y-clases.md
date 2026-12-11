# Modelo C4 y Diagrama de Clases del Backend

## 1. Modelo C4 -- Nivel 1: Diagrama de Contexto

```mermaid
flowchart TB
    REC["Recepcionista / Admisiones"]
    ODO["Odontólogo / Especialista"]
    AUX["Auxiliar / Higienista"]
    FAC["Facturación y Seguros"]
    SYS["Dental Clinic ERP\n(.NET 10 + PostgreSQL 16)"]
    PG["Almacenamiento Cifrado\n(Radiografías / PDFs)"]
    NOTIF["Proveedor SMTP / SMS\n(Recordatorios de Citas)"]

    REC --> SYS
    ODO --> SYS
    AUX --> SYS
    FAC --> SYS
    SYS --> PG
    SYS --> NOTIF
```

## 2. Modelo C4 -- Nivel 2: Contenedores

```mermaid
flowchart LR
    WEB["Frontend Web\n(HTML5 / CSS3 / TypeScript)"] -->|HTTPS + JWT| API["Backend Monolito Modular\n(ASP.NET Core .NET 10)"]
    API -->|EF Core + Dapper| DB["PostgreSQL 16\n(5 Esquemas Aislados)"]
    API -->|AES-256-GCM| OBJ["Almacenamiento de Objetos\n(Radiografías y Consentimientos)"]
    API -->|Outbox Worker| MSG["Cola / Notificaciones\n(Recordatorios)"]
```

## 3. Modelo C4 -- Nivel 3: Componentes del Backend

| Capa / Proyecto `.NET 10` | Componentes Clave | Responsabilidad |
| :--- | :--- | :--- |
| `DentalClinic.Domain` | `Patient`, `ClinicalEncounter`, `OdontogramEntry`, `TreatmentPlan`, `Appointment`, `Invoice` | Entidades, agregados, invariantes y eventos de dominio |
| `DentalClinic.Application` | `CreateAppointmentCommand`, `SignEncounterCommand`, `IssueInvoiceCommand`, `IUnitOfWork` | Casos de uso CQRS, validadores FluentValidation y puertos |
| `DentalClinic.Infrastructure` | `ClinicDbContext`, `AuditInterceptor`, `Argon2Hasher`, `AesGcmCryptoService` | Persistencia PostgreSQL, cifrado PHI, JWT y Outbox |
| `DentalClinic.Api` | `PatientsController`, `SchedulingController`, `ClinicalController`, `BillingController` | Endpoints REST OpenAPI v3, middlewares de seguridad y RBAC |

## 4. Diagrama de Clases del Núcleo de Dominio

```mermaid
classDiagram
    class Patient {
        +Guid Id
        +string NationalIdHash
        +string FullName
        +DateOnly DateOfBirth
        +MedicalHistory MedicalHistory
        +AddAllergy(allergy)
    }

    class Appointment {
        +Guid Id
        +Guid PatientId
        +Guid PractitionerId
        +Guid OperatoryId
        +DateTimeOffset StartsAt
        +DateTimeOffset EndsAt
        +AppointmentStatus Status
        +Confirm()
        +CheckIn()
        +Complete()
        +Cancel(reason)
    }

    class ClinicalEncounter {
        +Guid Id
        +Guid PatientId
        +Guid AppointmentId
        +Guid PractitionerId
        +SoapNotes Notes
        +bool IsSigned
        +DateTimeOffset? SignedAt
        +AttachConsent(consent)
        +AttachSterilization(cycle)
        +Sign(practitionerId)
    }

    class TreatmentPlan {
        +Guid Id
        +Guid PatientId
        +TreatmentPlanStatus Status
        +decimal TotalEstimated
        +AddItem(procedure, toothCode, surfaces)
        +Approve()
    }

    class Invoice {
        +Guid Id
        +string InvoiceNumber
        +InvoiceStatus Status
        +decimal TotalAmount
        +decimal PaidAmount
        +Issue()
        +RegisterPayment(amount, method)
    }

    Patient "1" --> "0..*" Appointment : programa
    Patient "1" --> "0..*" TreatmentPlan : aprueba
    Appointment "1" --> "0..1" ClinicalEncounter : origina
    Patient "1" --> "0..*" Invoice : recibe
```
