# Motor Clínico Odontológico, Reglas de Negocio y Escenarios BDD

## 1. Reglas de Negocio Críticas (Invariantes de Dominio)

| ID | Regla de Negocio | Módulo |
| :--- | :--- | :--- |
| **RN-01** | Todo paciente debe tener un `national_id_hash` único; registros de menores de edad exigen `guardian_name` y `guardian_phone_enc`. | `Clinical` |
| **RN-02** | Ningún procedimiento marcado con `requires_consent = true` puede firmarse en un encuentro sin un `InformedConsent` válido asociado. | `Clinical` |
| **RN-03** | Una vez firmado (`is_signed = true`), un `ClinicalEncounter` es estrictamente inmutable; correcciones posteriores crean un addendum enlazado. | `Clinical` |
| **RN-04** | El odontograma solo acepta códigos FDI válidos (11-18, 21-28, 31-38, 41-48, 51-55, 61-65, 71-75, 81-85). | `Clinical` |
| **RN-05** | Dos citas activas (`status NOT IN ('Cancelled', 'NoShow')`) no pueden traslaparse en tiempo para el mismo odontólogo ni para el mismo sillón. | `Scheduling` |
| **RN-06** | Un ciclo de esterilización con `biological_ok = false` o `expires_at < CURRENT_DATE` es rechazado al vincularse a un encuentro clínico. | `Inventory` |
| **RN-07** | El descuento de consumibles por procedimiento prioriza el lote vigente con fecha de vencimiento más próxima (FEFO: First-Expired, First-Out). | `Inventory` |
| **RN-08** | La suma de pagos aplicados a una factura nunca puede superar `total_amount`; al igualarse, el estado pasa automáticamente a `Paid`. | `Billing` |

## 2. Máquina de Estados del Encuentro Clínico

```mermaid
stateDiagram-v2
    [*] --> Abierto : Cita en InProgress
    Abierto --> PendienteConsentimiento : Procedimiento invasivo sin firma
    PendienteConsentimiento --> Abierto : Consentimiento firmado
    Abierto --> FirmadoInmutable : Firma digital del odontólogo
    FirmadoInmutable --> [*]
```

## 3. Escenarios de Comportamiento BDD (Gherkin)

```gherkin
Feature: Validación de bioseguridad y consentimiento al firmar encuentro clínico

  Scenario: Bloqueo de firma por ausencia de consentimiento informado en cirugía oral
    Given un paciente con cita en estado "InProgress" para "Exodoncia compleja (requires_consent=true)"
    And el encuentro clínico no tiene un registro en "informed_consents"
    When el odontólogo intenta firmar el encuentro clínico
    Then el sistema rechaza la operación con estado HTTP 422 y código "CONSENT_REQUIRED"
    And el encuentro permanece editable sin emitir evento de facturación

  Scenario: Rechazo de paquete de instrumental con ciclo de esterilización vencido
    Given un ciclo de esterilización "BATCH-2026-001" con fecha de expiración vencida
    When el auxiliar intenta asociar "BATCH-2026-001" al encuentro clínico
    Then el sistema rechaza la asociación con código "STERILIZATION_EXPIRED"
```
