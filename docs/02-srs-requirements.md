# Software Requirements Specification (SRS)

Aligned with **ISO/IEC/IEEE 29148** (Systems and software engineering -- Requirements engineering) and **ISO/IEC 25010** (Systems and software Quality Requirements and Evaluation).

## 1. Purpose and Scope

This document specifies the functional and non-functional requirements for the Dental Clinic ERP and Clinical Management System. It serves as the contractual baseline for system architecture, database design, implementation, and verification testing.

## 2. User Roles (Actors)

| Role ID | Role Name | Responsibilities |
| :--- | :--- | :--- |
| **ACT-01** | Clinic Administrator | System configuration, user/role management, procedure catalog, financial oversight, and audit review. |
| **ACT-02** | Dentist / Specialist | Clinical examination, odontogram/periodontogram charting, treatment planning, procedure execution, and prescriptions. |
| **ACT-03** | Dental Hygienist / Assistant | Preliminary charting, sterilization cycle logging, operatory preparation, and post-procedure instructions. |
| **ACT-04** | Receptionist / Front Desk | Patient registration, appointment scheduling, check-in/out, and invoice collection. |
| **ACT-05** | Billing / Insurance Coordinator | Invoice reconciliation, insurance claim submission, and payment plan management. |

## 3. Functional Requirements

### 3.1 Patient Administration and Electronic Health Record (EHR)

- **FR-01 (Patient Registration)**: The system shall register patients with unique national identification, full legal name, date of birth, contact details, emergency contact, and insurance policy metadata. Duplicate national identifiers shall be rejected.
- **FR-02 (Medical Anamnesis and Alerts)**: The system shall record systemic conditions (e.g., diabetes, hypertension, coagulation disorders), current medications, and allergies, displaying high-visibility clinical alerts before any procedure is initiated.
- **FR-03 (Informed Consent Management)**: The system shall generate procedure-specific informed consent documents, capture electronic signatures with timestamp and signer metadata, and block invasive procedure execution until valid consent is recorded.

### 3.2 Clinical Charting and Diagnostics

- **FR-04 (FDI Odontogram)**: The system shall maintain a versioned odontogram using ISO 3950 (FDI) tooth numbering (permanent 11-48, deciduous 51-85) and per-surface states (Mesial, Distal, Occlusal/Incisal, Vestibular, Lingual/Palatal).
- **FR-05 (Periodontogram)**: The system shall record six-point probing depths, gingival margin levels, bleeding on probing, furcation grades, and tooth mobility per periodontal examination.
- **FR-06 (Diagnostic Imaging Metadata)**: The system shall associate periapical, panoramic (OPG), and CBCT imaging files with patient encounters using integrity hashes (SHA-256) and encrypted object references.

### 3.3 Treatment Planning and Procedure Execution

- **FR-07 (Standardized Procedure Catalog)**: The system shall maintain a configurable catalog of dental procedures across all specialties (preventive, restorative, endodontics, periodontics, prosthodontics, orthodontics, oral surgery, pediatric dentistry) with standard codes, estimated duration, and base pricing.
- **FR-08 (Multi-Phase Treatment Plans)**: The system shall allow practitioners to create sequenced treatment plans linked to odontogram findings, calculate total estimates, and track patient acceptance per phase.
- **FR-09 (Clinical Encounter and SOAP Notes)**: The system shall record clinical encounters (Subjective, Objective, Assessment, Plan), executed procedures, materials consumed, and practitioner digital sign-off. Signed encounters shall be immutable; corrections require an addendum record.
- **FR-10 (Digital Prescriptions)**: The system shall generate structured pharmacological prescriptions with dosage, frequency, duration, and allergy cross-checks against the patient EHR.

### 3.4 Scheduling and Operatory Management

- **FR-11 (Practitioner and Chair Scheduling)**: The system shall schedule appointments assigning a patient, practitioner, and operatory chair while preventing double-booking of either practitioner or chair.
- **FR-12 (Appointment State Machine)**: The system shall enforce valid appointment transitions: `Scheduled -> Confirmed -> CheckedIn -> InProgress -> Completed` or `Cancelled` / `NoShow`, recording timestamps and cancellation reasons.

### 3.5 Billing, Insurance, and Financial Control

- **FR-13 (Automated Invoicing)**: The system shall generate itemized invoices from completed or approved treatment plan items, applying tax rules, discounts, and insurance coverage percentages.
- **FR-14 (Split and Partial Payments)**: The system shall support multiple payment methods (cash, card, bank transfer, insurance remittance) and installment tracking against a single invoice.

### 3.6 Inventory and Sterilization Traceability

- **FR-15 (Consumable Stock and Lot Tracking)**: The system shall track dental consumables by SKU, lot number, expiration date, and minimum stock threshold, deducting quantities upon procedure completion.
- **FR-16 (Autoclave Sterilization Logs)**: The system shall record sterilization cycles (autoclave unit, cycle number, temperature, pressure, biological indicator result) and link sterilized instrument packs to clinical encounters.

## 4. Non-Functional Requirements (ISO/IEC 25010)

| Category | ID | Requirement | Verification Target |
| :--- | :--- | :--- | :--- |
| **Performance Efficiency** | NFR-01 | API p95 response time for clinical reads and scheduling queries shall not exceed 250 ms under 200 concurrent users. | Load test (k6) |
| **Reliability** | NFR-02 | System availability shall be at least 99.9% during clinic operating hours, with zero data loss on committed transactions (RPO = 0). | Failover and backup drill |
| **Security** | NFR-03 | All EHR data in transit shall use TLS 1.3; sensitive PII/PHI columns and attachments shall be encrypted at rest (AES-256). | Security audit / OWASP ASVS |
| **Security** | NFR-04 | Every clinical read, write, and export shall emit an immutable audit log entry containing actor, timestamp, IP, and entity diff. | Integration test |
| **Maintainability** | NFR-05 | Core domain logic shall achieve at least 85% unit test coverage with zero dependencies on infrastructure frameworks. | CI coverage gate |
| **Usability / A11y** | NFR-06 | Web interfaces shall conform to WCAG 2.1 Level AA and support full keyboard navigation for clinical charting. | Accessibility audit |
| **Portability** | NFR-07 | Services shall run in OCI-compliant containers with deterministic database migrations. | Container build test |
