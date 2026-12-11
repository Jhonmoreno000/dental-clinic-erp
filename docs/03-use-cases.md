# Use Case Specifications

This document defines the primary operational and clinical use cases traced to the Software Requirements Specification (`docs/02-srs-requirements.md`).

---

## UC-01: Register Patient and Medical Anamnesis

- **Primary Actor**: Receptionist (ACT-04) / Dentist (ACT-02)
- **Traceability**: FR-01, FR-02, NFR-03, NFR-04
- **Preconditions**: Actor is authenticated and holds `patients:write` permission.
- **Main Success Scenario**:
  1. Actor submits patient demographics (legal name, national ID, date of birth, contact info).
  2. System validates national ID uniqueness and field formats.
  3. System creates the `Patient` record and initializes an empty `MedicalHistory` profile.
  4. Actor records allergies, chronic conditions, and current medications.
  5. System flags high-risk systemic alerts (e.g., penicillin allergy, anticoagulant therapy) and writes an audit event.
- **Alternative Flows**:
  - *A1 (Minor Patient)*: System requires legal guardian identification and contact details before saving.
- **Exception Flows**:
  - *E1 (Duplicate National ID)*: System rejects creation with HTTP 409 Conflict and returns a reference to the existing record identifier.
- **Postconditions**: Patient EHR is active and searchable for scheduling and clinical charting.

---

## UC-02: Schedule Appointment with Conflict Detection

- **Primary Actor**: Receptionist (ACT-04)
- **Traceability**: FR-11, FR-12, NFR-01
- **Preconditions**: Patient is registered; practitioner schedule and operatory chairs are configured.
- **Main Success Scenario**:
  1. Actor selects patient, practitioner, procedure type (to derive default duration), and preferred date/time.
  2. System queries practitioner availability and operatory chair occupancy.
  3. Actor selects an available slot and operatory chair.
  4. System creates the appointment in `Scheduled` state using optimistic/serializable conflict checks.
- **Exception Flows**:
  - *E1 (Slot Contention)*: If another transaction books the practitioner or chair concurrently, the system rejects with HTTP 409 Conflict and prompts slot refresh.
- **Postconditions**: Appointment is persisted and visible on the clinic schedule.

---

## UC-03: Perform Dental Examination and Update Odontogram

- **Primary Actor**: Dentist / Specialist (ACT-02)
- **Traceability**: FR-02, FR-04, FR-05, FR-06, NFR-04
- **Preconditions**: Appointment is in `CheckedIn` or `InProgress` state; practitioner is assigned.
- **Main Success Scenario**:
  1. System displays patient medical alerts (allergies, systemic conditions).
  2. Practitioner inspects the current FDI odontogram and periodontal chart.
  3. Practitioner records new findings per tooth and surface (e.g., caries on 36-MO, existing crown on 11).
  4. Practitioner attaches diagnostic radiograph metadata and enters SOAP assessment notes.
  5. System saves a new immutable snapshot version of the odontogram linked to the encounter.
- **Postconditions**: Updated clinical baseline is stored; findings are available for treatment planning.

---

## UC-04: Create and Approve Multi-Phase Treatment Plan

- **Primary Actor**: Dentist / Specialist (ACT-02)
- **Traceability**: FR-07, FR-08
- **Preconditions**: Patient has an active EHR and diagnostic findings.
- **Main Success Scenario**:
  1. Practitioner selects procedures from the standardized catalog and maps each to target teeth/surfaces or arches.
  2. Practitioner organizes items into clinical phases (e.g., Phase 1: Emergency/Endodontics, Phase 2: Restorative, Phase 3: Prosthodontics).
  3. System computes itemized fees, applicable discounts, and estimated insurance coverage.
  4. Patient reviews and accepts the treatment plan (full or phase-by-phase).
  5. System transitions the treatment plan status to `Approved`.
- **Alternative Flows**:
  - *A1 (Alternative Plan)*: Practitioner creates an alternative option (e.g., implant vs. fixed bridge) for patient comparison.
- **Postconditions**: Approved procedures are queued for scheduling and execution.

---

## UC-05: Execute Clinical Procedure with Informed Consent and Sterilization Traceability

- **Primary Actor**: Dentist / Specialist (ACT-02), Dental Assistant (ACT-03)
- **Traceability**: FR-03, FR-09, FR-15, FR-16, NFR-04
- **Preconditions**: Appointment is `InProgress`; if the procedure is invasive, a signed `InformedConsent` must exist.
- **Main Success Scenario**:
  1. System verifies presence of a valid signed informed consent for invasive procedures.
  2. Assistant scans or enters the sterilization batch code of the instrument pack used.
  3. Practitioner performs the procedure and records clinical notes, anesthesia type/dosage, and consumables used.
  4. Practitioner digitally signs the clinical encounter.
  5. System locks the encounter as immutable, deducts consumed inventory lots, updates the odontogram tooth state, and marks the treatment plan item as `Completed`.
- **Exception Flows**:
  - *E1 (Missing Consent)*: System blocks encounter completion until informed consent is signed and attached.
  - *E2 (Expired Sterilization Batch)*: System rejects the batch code and alerts the assistant.
- **Postconditions**: Procedure is clinically documented, inventory is decremented, and billing trigger event is emitted.

---

## UC-06: Generate Invoice and Process Split Payment

- **Primary Actor**: Receptionist (ACT-04) / Billing Coordinator (ACT-05)
- **Traceability**: FR-13, FR-14, NFR-02, NFR-04
- **Preconditions**: One or more completed procedures or approved billable items exist.
- **Main Success Scenario**:
  1. System aggregates unbilled completed procedures into a draft invoice.
  2. Actor verifies tax calculation and insurance co-pay split.
  3. Actor finalizes the invoice (`Issued` state).
  4. Actor records one or more payments (e.g., partial card payment plus pending insurance claim).
  5. System updates invoice balance and transitions state to `PartiallyPaid` or `Paid`.
- **Exception Flows**:
  - *E1 (Overpayment)*: System rejects payment amounts exceeding remaining invoice balance.
- **Postconditions**: Financial ledger and patient balance are updated with full audit trail.
