-- Dental Clinic ERP - PostgreSQL 16 Relational Schema
-- Enforces 3NF, bounded-context schema isolation, auditability, and scheduling exclusion constraints.

CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE SCHEMA IF NOT EXISTS security;
CREATE SCHEMA IF NOT EXISTS clinical;
CREATE SCHEMA IF NOT EXISTS scheduling;
CREATE SCHEMA IF NOT EXISTS inventory;
CREATE SCHEMA IF NOT EXISTS billing;

-- ============================================================================
-- SECURITY SCHEMA
-- ============================================================================

CREATE TABLE security.roles (
    id              UUID PRIMARY KEY,
    code            VARCHAR(32) NOT NULL UNIQUE,
    name            VARCHAR(64) NOT NULL,
    description     TEXT
);

CREATE TABLE security.users (
    id              UUID PRIMARY KEY,
    email           VARCHAR(255) NOT NULL UNIQUE,
    password_hash   TEXT NOT NULL,
    mfa_enabled     BOOLEAN NOT NULL DEFAULT FALSE,
    mfa_secret_enc  BYTEA,
    is_active       BOOLEAN NOT NULL DEFAULT TRUE,
    failed_attempts SMALLINT NOT NULL DEFAULT 0,
    locked_until    TIMESTAMPTZ,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version         INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE security.user_roles (
    user_id         UUID NOT NULL REFERENCES security.users(id) ON DELETE CASCADE,
    role_id         UUID NOT NULL REFERENCES security.roles(id) ON DELETE CASCADE,
    assigned_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, role_id)
);

CREATE TABLE security.audit_logs (
    event_id        UUID NOT NULL,
    occurred_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actor_user_id   UUID REFERENCES security.users(id),
    actor_role      VARCHAR(32) NOT NULL,
    source_ip       INET,
    action          VARCHAR(32) NOT NULL,
    resource_type   VARCHAR(64) NOT NULL,
    resource_id     VARCHAR(64) NOT NULL,
    payload_diff    JSONB,
    previous_hash   CHAR(64) NOT NULL,
    entry_hash      CHAR(64) NOT NULL,
    PRIMARY KEY (event_id, occurred_at_utc)
);

-- ============================================================================
-- CLINICAL SCHEMA
-- ============================================================================

CREATE TABLE clinical.patients (
    id                  UUID PRIMARY KEY,
    national_id_hash    CHAR(64) NOT NULL UNIQUE,
    national_id_enc     BYTEA NOT NULL,
    first_name          VARCHAR(100) NOT NULL,
    last_name           VARCHAR(100) NOT NULL,
    date_of_birth       DATE NOT NULL,
    biological_sex      VARCHAR(16) NOT NULL CHECK (biological_sex IN ('Female', 'Male', 'Intersex', 'Unspecified')),
    phone_enc           BYTEA NOT NULL,
    email_enc           BYTEA,
    guardian_name       VARCHAR(200),
    guardian_phone_enc  BYTEA,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinical.medical_histories (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL UNIQUE REFERENCES clinical.patients(id),
    allergies           JSONB NOT NULL DEFAULT '[]'::jsonb,
    systemic_conditions JSONB NOT NULL DEFAULT '[]'::jsonb,
    current_medications JSONB NOT NULL DEFAULT '[]'::jsonb,
    has_high_risk_alert BOOLEAN NOT NULL DEFAULT FALSE,
    alert_summary       VARCHAR(500),
    updated_by          UUID NOT NULL REFERENCES security.users(id),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinical.procedure_catalog (
    id                  UUID PRIMARY KEY,
    standard_code       VARCHAR(24) NOT NULL UNIQUE,
    specialty           VARCHAR(48) NOT NULL,
    name                VARCHAR(160) NOT NULL,
    default_duration_min SMALLINT NOT NULL CHECK (default_duration_min > 0),
    base_price          NUMERIC(12, 2) NOT NULL CHECK (base_price >= 0),
    requires_consent    BOOLEAN NOT NULL DEFAULT FALSE,
    is_active           BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE clinical.treatment_plans (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    created_by          UUID NOT NULL REFERENCES security.users(id),
    title               VARCHAR(160) NOT NULL,
    status              VARCHAR(24) NOT NULL CHECK (status IN ('Draft', 'Proposed', 'Approved', 'InProgress', 'Completed', 'Cancelled')),
    total_estimated     NUMERIC(12, 2) NOT NULL DEFAULT 0,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    approved_at         TIMESTAMPTZ,
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinical.treatment_plan_items (
    id                  UUID PRIMARY KEY,
    treatment_plan_id   UUID NOT NULL REFERENCES clinical.treatment_plans(id) ON DELETE CASCADE,
    procedure_id        UUID NOT NULL REFERENCES clinical.procedure_catalog(id),
    phase_number        SMALLINT NOT NULL DEFAULT 1 CHECK (phase_number >= 1),
    fdi_tooth_code      SMALLINT CHECK (fdi_tooth_code BETWEEN 11 AND 85),
    surfaces            VARCHAR(10),
    quoted_price        NUMERIC(12, 2) NOT NULL CHECK (quoted_price >= 0),
    status              VARCHAR(24) NOT NULL CHECK (status IN ('Planned', 'Scheduled', 'Completed', 'Cancelled'))
);

-- ============================================================================
-- SCHEDULING SCHEMA
-- ============================================================================

CREATE TABLE scheduling.practitioners (
    id                  UUID PRIMARY KEY,
    user_id             UUID NOT NULL UNIQUE REFERENCES security.users(id),
    license_number      VARCHAR(64) NOT NULL UNIQUE,
    specialty           VARCHAR(64) NOT NULL,
    is_active           BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE scheduling.operatories (
    id                  UUID PRIMARY KEY,
    code                VARCHAR(16) NOT NULL UNIQUE,
    name                VARCHAR(64) NOT NULL,
    is_active           BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE scheduling.appointments (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    practitioner_id     UUID NOT NULL REFERENCES scheduling.practitioners(id),
    operatory_id        UUID NOT NULL REFERENCES scheduling.operatories(id),
    starts_at           TIMESTAMPTZ NOT NULL,
    ends_at             TIMESTAMPTZ NOT NULL,
    status              VARCHAR(24) NOT NULL CHECK (status IN ('Scheduled', 'Confirmed', 'CheckedIn', 'InProgress', 'Completed', 'Cancelled', 'NoShow')),
    cancellation_reason VARCHAR(255),
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version             INTEGER NOT NULL DEFAULT 1,
    CHECK (ends_at > starts_at),
    EXCLUDE USING gist (
        practitioner_id WITH =,
        tstzrange(starts_at, ends_at, '[)') WITH &&
    ) WHERE (status NOT IN ('Cancelled', 'NoShow')),
    EXCLUDE USING gist (
        operatory_id WITH =,
        tstzrange(starts_at, ends_at, '[)') WITH &&
    ) WHERE (status NOT IN ('Cancelled', 'NoShow'))
);

-- ============================================================================
-- CLINICAL ENCOUNTERS AND CHARTING
-- ============================================================================

CREATE TABLE clinical.clinical_encounters (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    appointment_id      UUID UNIQUE REFERENCES scheduling.appointments(id),
    practitioner_id     UUID NOT NULL REFERENCES scheduling.practitioners(id),
    soap_subjective     TEXT NOT NULL,
    soap_objective      TEXT NOT NULL,
    soap_assessment     TEXT NOT NULL,
    soap_plan           TEXT NOT NULL,
    is_signed           BOOLEAN NOT NULL DEFAULT FALSE,
    signed_at           TIMESTAMPTZ,
    signature_hash      CHAR(64),
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE clinical.odontogram_entries (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    encounter_id        UUID NOT NULL REFERENCES clinical.clinical_encounters(id),
    fdi_tooth_code      SMALLINT NOT NULL CHECK (fdi_tooth_code BETWEEN 11 AND 85),
    surface             VARCHAR(12) NOT NULL CHECK (surface IN ('M', 'D', 'O', 'I', 'V', 'L', 'ROOT', 'WHOLE')),
    condition_code      VARCHAR(32) NOT NULL,
    clinical_notes      VARCHAR(255),
    recorded_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE clinical.informed_consents (
    id                  UUID PRIMARY KEY,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    encounter_id        UUID NOT NULL REFERENCES clinical.clinical_encounters(id),
    document_hash       CHAR(64) NOT NULL,
    signer_name         VARCHAR(200) NOT NULL,
    signer_relationship VARCHAR(32) NOT NULL CHECK (signer_relationship IN ('Patient', 'LegalGuardian')),
    signed_at           TIMESTAMPTZ NOT NULL,
    source_ip           INET
);

-- ============================================================================
-- INVENTORY AND STERILIZATION SCHEMA
-- ============================================================================

CREATE TABLE inventory.consumables (
    id                  UUID PRIMARY KEY,
    sku                 VARCHAR(48) NOT NULL UNIQUE,
    name                VARCHAR(160) NOT NULL,
    unit_of_measure     VARCHAR(24) NOT NULL,
    minimum_stock       INTEGER NOT NULL DEFAULT 0 CHECK (minimum_stock >= 0)
);

CREATE TABLE inventory.consumable_lots (
    id                  UUID PRIMARY KEY,
    consumable_id       UUID NOT NULL REFERENCES inventory.consumables(id),
    lot_number          VARCHAR(64) NOT NULL,
    expiration_date     DATE NOT NULL,
    quantity_available  NUMERIC(12, 3) NOT NULL CHECK (quantity_available >= 0),
    UNIQUE (consumable_id, lot_number)
);

CREATE TABLE inventory.sterilization_cycles (
    id                  UUID PRIMARY KEY,
    autoclave_code      VARCHAR(32) NOT NULL,
    batch_code          VARCHAR(64) NOT NULL UNIQUE,
    cycle_timestamp     TIMESTAMPTZ NOT NULL,
    temperature_c       NUMERIC(5, 2) NOT NULL,
    pressure_kpa        NUMERIC(6, 2) NOT NULL,
    biological_ok       BOOLEAN NOT NULL,
    expires_at          DATE NOT NULL,
    operator_user_id    UUID NOT NULL REFERENCES security.users(id)
);

CREATE TABLE inventory.encounter_sterilizations (
    encounter_id            UUID NOT NULL REFERENCES clinical.clinical_encounters(id),
    sterilization_cycle_id  UUID NOT NULL REFERENCES inventory.sterilization_cycles(id),
    attached_at             TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (encounter_id, sterilization_cycle_id)
);

-- ============================================================================
-- BILLING SCHEMA
-- ============================================================================

CREATE TABLE billing.invoices (
    id                  UUID PRIMARY KEY,
    invoice_number      VARCHAR(32) NOT NULL UNIQUE,
    patient_id          UUID NOT NULL REFERENCES clinical.patients(id),
    status              VARCHAR(24) NOT NULL CHECK (status IN ('Draft', 'Issued', 'PartiallyPaid', 'Paid', 'Voided')),
    subtotal            NUMERIC(12, 2) NOT NULL CHECK (subtotal >= 0),
    tax_amount          NUMERIC(12, 2) NOT NULL CHECK (tax_amount >= 0),
    total_amount        NUMERIC(12, 2) NOT NULL CHECK (total_amount >= 0),
    paid_amount         NUMERIC(12, 2) NOT NULL DEFAULT 0 CHECK (paid_amount >= 0),
    issued_at           TIMESTAMPTZ,
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE billing.invoice_lines (
    id                  UUID PRIMARY KEY,
    invoice_id          UUID NOT NULL REFERENCES billing.invoices(id) ON DELETE CASCADE,
    plan_item_id        UUID REFERENCES clinical.treatment_plan_items(id),
    description         VARCHAR(200) NOT NULL,
    quantity            SMALLINT NOT NULL CHECK (quantity > 0),
    unit_price          NUMERIC(12, 2) NOT NULL CHECK (unit_price >= 0),
    line_total          NUMERIC(12, 2) NOT NULL CHECK (line_total >= 0)
);

CREATE TABLE billing.payments (
    id                  UUID PRIMARY KEY,
    invoice_id          UUID NOT NULL REFERENCES billing.invoices(id),
    method              VARCHAR(24) NOT NULL CHECK (method IN ('Cash', 'Card', 'BankTransfer', 'Insurance')),
    amount              NUMERIC(12, 2) NOT NULL CHECK (amount > 0),
    reference_code      VARCHAR(64),
    received_by         UUID NOT NULL REFERENCES security.users(id),
    received_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- PERFORMANCE INDEXES
-- ============================================================================

CREATE INDEX idx_appointments_patient_time ON scheduling.appointments (patient_id, starts_at DESC);
CREATE INDEX idx_encounters_patient_time ON clinical.clinical_encounters (patient_id, created_at DESC);
CREATE INDEX idx_odontogram_patient_tooth ON clinical.odontogram_entries (patient_id, fdi_tooth_code, recorded_at DESC);
CREATE INDEX idx_invoices_patient_status ON billing.invoices (patient_id, status);
CREATE INDEX idx_audit_resource ON security.audit_logs (resource_type, resource_id, occurred_at_utc DESC);
