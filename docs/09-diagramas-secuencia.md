# Diagramas de Secuencia

Este documento modela las interacciones temporales entre actores, frontend, API REST, dominio y base de datos para los tres flujos críticos del sistema.

## 1. Agendamiento con Prevención de Colisión (UC-02)

```mermaid
sequenceDiagram
    actor REC as Recepcionista
    participant UI as Frontend TS
    participant API as SchedulingController
    participant APP as CreateAppointmentHandler
    participant DB as PostgreSQL (scheduling)

    REC->>UI: Selecciona paciente, profesional, sillón y horario
    UI->>API: POST /api/v1/appointments (JWT + payload)
    API->>APP: Dispatch CreateAppointmentCommand
    APP->>DB: BEGIN TRANSACTION
    APP->>DB: INSERT INTO scheduling.appointments (...)
    alt Sin traslape de profesional ni sillón
        DB-->>APP: 1 row inserted
        APP->>DB: INSERT INTO security.audit_logs (...)
        APP->>DB: COMMIT
        APP-->>API: 201 Created (AppointmentDto)
        API-->>UI: 201 Created
    else Violación EXCLUDE USING gist
        DB-->>APP: SQLSTATE 23P01 (exclusion_violation)
        APP->>DB: ROLLBACK
        APP-->>API: ConflictException
        API-->>UI: 409 Conflict (Horario ocupado)
    end
```

## 2. Ejecución Clínica, Consentimiento y Esterilización (UC-05)

```mermaid
sequenceDiagram
    actor ODO as Odontólogo
    actor AUX as Auxiliar
    participant API as ClinicalController
    participant DOM as ClinicalEncounter (Aggregate)
    participant DB as PostgreSQL (clinical / inventory)

    AUX->>API: POST /api/v1/encounters/{id}/sterilization
    API->>DB: Verificar batch_code y expires_at >= CURRENT_DATE
    DB-->>API: Lote autoclave vigente
    ODO->>API: POST /api/v1/encounters/{id}/sign
    API->>DOM: encounter.Sign(practitionerId)
    alt Falta consentimiento informado en procedimiento invasivo
        DOM-->>API: DomainException (ConsentRequired)
        API-->>ODO: 422 Unprocessable Entity
    else Invariantes válidas
        DOM-->>API: ProcedureCompletedDomainEvent
        API->>DB: Guardar encuentro firmado + odontograma + Outbox
        DB-->>API: COMMIT
        API-->>ODO: 200 OK (Encuentro bloqueado e inmutable)
    end
```

## 3. Facturación y Pago Mixto (UC-06)

```mermaid
sequenceDiagram
    actor FAC as Facturación
    participant API as BillingController
    participant INV as Invoice (Aggregate)
    participant DB as PostgreSQL (billing)

    FAC->>API: POST /api/v1/invoices (planItemIds)
    API->>DB: Consultar ítems completados no facturados
    API->>INV: Calcular subtotal, impuestos y cobertura
    API->>DB: INSERT billing.invoices + billing.invoice_lines
    API-->>FAC: 201 Created (Invoice Issued)

    FAC->>API: POST /api/v1/invoices/{id}/payments
    API->>INV: invoice.RegisterPayment(amount, method)
    alt Monto <= saldo pendiente
        INV-->>API: Estado PartiallyPaid o Paid
        API->>DB: INSERT billing.payments + UPDATE version
        API-->>FAC: 200 OK (Saldo actualizado)
    else Monto > saldo pendiente
        INV-->>API: DomainException (OverpaymentNotAllowed)
        API-->>FAC: 422 Unprocessable Entity
    end
```
