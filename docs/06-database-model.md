# Database Architecture and Relational Model

## 1. Design Principles

- **Normalization**: Third Normal Form (3NF) across transactional entities to eliminate update anomalies, paired with versioned JSONB snapshots only where clinical chart flexibility is required (e.g., six-point periodontal measurements).
- **Schema Isolation**: Logical separation into five PostgreSQL schemas matching the Modular Monolith bounded contexts: `security`, `clinical`, `scheduling`, `inventory`, `billing`.
- **Primary Keys**: `UUID` (application-generated UUIDv7 for time-ordered B-tree index locality).
- **Temporal Precision**: All timestamps stored as `TIMESTAMPTZ` in UTC.
- **Optimistic Concurrency**: Mutable aggregate roots include an integer `version` column checked on every update.
- **Soft Delete vs. Immutability**: Clinical encounters, signed consents, odontogram snapshots, invoices, and audit logs are never hard-deleted.

## 2. Entity-Relationship Overview

```mermaid
erDiagram
    PATIENT ||--o{ MEDICAL_HISTORY : "has"
    PATIENT ||--o{ APPOINTMENT : "books"
    PATIENT ||--o{ TREATMENT_PLAN : "receives"
    PATIENT ||--o{ CLINICAL_ENCOUNTER : "attends"
    PATIENT ||--o{ INVOICE : "billed"

    PRACTITIONER ||--o{ APPOINTMENT : "assigned"
    PRACTITIONER ||--o{ CLINICAL_ENCOUNTER : "performs"
    OPERATORY ||--o{ APPOINTMENT : "hosts"

    APPOINTMENT ||--o| CLINICAL_ENCOUNTER : "initiates"
    TREATMENT_PLAN ||--|{ TREATMENT_PLAN_ITEM : "contains"
    PROCEDURE_CATALOG ||--o{ TREATMENT_PLAN_ITEM : "defines"

    CLINICAL_ENCOUNTER ||--o{ ODONTOGRAM_ENTRY : "records"
    CLINICAL_ENCOUNTER ||--o{ INFORMED_CONSENT : "requires"
    CLINICAL_ENCOUNTER ||--o{ ENCOUNTER_STERILIZATION : "traces"
    STERILIZATION_CYCLE ||--o{ ENCOUNTER_STERILIZATION : "used_in"

    INVOICE ||--|{ INVOICE_LINE : "itemizes"
    INVOICE ||--o{ PAYMENT : "settled_by"
```

## 3. Schema Summary

| Schema | Core Tables | Responsibility |
| :--- | :--- | :--- |
| `security` | `users`, `roles`, `user_roles`, `audit_logs` | Authentication, RBAC, hash-chained audit trail |
| `clinical` | `patients`, `medical_histories`, `procedure_catalog`, `treatment_plans`, `treatment_plan_items`, `clinical_encounters`, `odontogram_entries`, `informed_consents`, `prescriptions` | Patient EHR, charting, treatment planning, clinical execution |
| `scheduling` | `practitioners`, `operatories`, `appointments` | Provider schedules, chair allocation, conflict prevention |
| `inventory` | `consumables`, `consumable_lots`, `sterilization_cycles`, `encounter_sterilizations` | Lot/expiration stock control and autoclave traceability |
| `billing` | `invoices`, `invoice_lines`, `payments` | Itemized billing, insurance co-pay, split payments |

## 4. Indexing and Concurrency Strategy

- **Double-Booking Prevention**: Exclusion constraints (`EXCLUDE USING gist`) or composite partial unique indexes on `scheduling.appointments` over `(practitioner_id, tstzrange(starts_at, ends_at))` and `(operatory_id, tstzrange(starts_at, ends_at))` where `status NOT IN ('Cancelled', 'NoShow')`.
- **Patient Lookup**: Unique index on `clinical.patients(national_id_hash)` and trigram (`pg_trgm`) index on normalized patient name.
- **Audit Log Retention**: Range partitioning on `security.audit_logs(occurred_at_utc)` by month for archival and fast compliance queries.

See [schema.sql](database/schema.sql) for the complete PostgreSQL 16 DDL implementation.
