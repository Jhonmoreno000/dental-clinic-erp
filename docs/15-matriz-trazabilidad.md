# Matriz de Trazabilidad Completa

Vincula cada Requisito Funcional (`FR`), Caso de Uso (`UC`), tabla de PostgreSQL, endpoint REST y nivel de verificación automática.

| Requisito | Caso de Uso | Tablas PostgreSQL | Endpoint REST Principal | Verificación QA |
| :--- | :--- | :--- | :--- | :--- |
| `FR-01` | `UC-01` | `clinical.patients` | `POST /api/v1/patients` | Integración (unicidad) + E2E |
| `FR-02` | `UC-01`, `UC-03` | `clinical.medical_histories` | `PUT /api/v1/patients/{id}/medical-history` | Unitaria + Integración |
| `FR-03` | `UC-05` | `clinical.informed_consents` | `POST /api/v1/encounters/{id}/consents` | Unitaria (`RN-02`) + BDD |
| `FR-04` | `UC-03` | `clinical.odontogram_entries` | `POST /api/v1/encounters/{id}/odontogram` | Unitaria (`RN-04`) + E2E |
| `FR-05` | `UC-03` | `clinical.odontogram_entries` | `GET /api/v1/patients/{id}/odontogram` | Integración + E2E |
| `FR-07` | `UC-04` | `clinical.procedure_catalog` | `GET /api/v1/procedures` | Integración |
| `FR-08` | `UC-04` | `clinical.treatment_plans`, `treatment_plan_items` | `POST /api/v1/treatment-plans` | Unitaria + Integración |
| `FR-09` | `UC-05` | `clinical.clinical_encounters` | `POST /api/v1/encounters/{id}/sign` | Unitaria (`RN-03`) + BDD |
| `FR-11` | `UC-02` | `scheduling.appointments` | `POST /api/v1/appointments` | Integración (`EXCLUDE gist`) + k6 |
| `FR-12` | `UC-02` | `scheduling.appointments` | `PATCH /api/v1/appointments/{id}/status` | Unitaria (máquina estados) |
| `FR-13` | `UC-06` | `billing.invoices`, `billing.invoice_lines` | `POST /api/v1/invoices` | Unitaria + Integración |
| `FR-14` | `UC-06` | `billing.payments` | `POST /api/v1/invoices/{id}/payments` | Unitaria (`RN-08`) + E2E |
| `FR-15` | `UC-05` | `inventory.consumables`, `consumable_lots` | `POST /api/v1/inventory/consume` | Unitaria (`RN-07` FEFO) |
| `FR-16` | `UC-05` | `inventory.sterilization_cycles`, `encounter_sterilizations` | `POST /api/v1/encounters/{id}/sterilization` | Unitaria (`RN-06`) + BDD |
