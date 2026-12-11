# Arquitectura de Base de Datos y Modelo Relacional

## 1. Principios de Diseño

- **Normalización**: Tercera Forma Normal (3FN) en todas las entidades transaccionales para eliminar anomalías de actualización, combinada con `JSONB` versionado únicamente donde la flexibilidad clínica lo requiere (ej. mediciones periodontales de seis sitios).
- **Aislamiento por Esquemas**: Separación lógica en cinco esquemas PostgreSQL alineados con los contextos delimitados del Monolito Modular: `security`, `clinical`, `scheduling`, `inventory` y `billing`.
- **Llaves Primarias**: `UUID` (UUIDv7 generado en aplicación para localidad temporal en índices B-tree).
- **Precisión Temporal**: Todas las marcas de tiempo almacenadas como `TIMESTAMPTZ` en UTC.
- **Concurrencia Optimista**: Las raíces de agregado mutables incluyen una columna entera `version` verificada en cada actualización.
- **Inmutabilidad frente a Borrado Lógico**: Los encuentros clínicos, consentimientos firmados, instantáneas de odontograma, facturas y registros de auditoría nunca se eliminan físicamente.

## 2. Diagrama Entidad-Relación (Vista General)

```mermaid
erDiagram
    PATIENT ||--o{ MEDICAL_HISTORY : "posee"
    PATIENT ||--o{ APPOINTMENT : "agenda"
    PATIENT ||--o{ TREATMENT_PLAN : "recibe"
    PATIENT ||--o{ CLINICAL_ENCOUNTER : "atiende"
    PATIENT ||--o{ INVOICE : "factura"

    PRACTITIONER ||--o{ APPOINTMENT : "asignado"
    PRACTITIONER ||--o{ CLINICAL_ENCOUNTER : "ejecuta"
    OPERATORY ||--o{ APPOINTMENT : "aloja"

    APPOINTMENT ||--o| CLINICAL_ENCOUNTER : "origina"
    TREATMENT_PLAN ||--|{ TREATMENT_PLAN_ITEM : "contiene"
    PROCEDURE_CATALOG ||--o{ TREATMENT_PLAN_ITEM : "define"

    CLINICAL_ENCOUNTER ||--o{ ODONTOGRAM_ENTRY : "registra"
    CLINICAL_ENCOUNTER ||--o{ INFORMED_CONSENT : "exige"
    CLINICAL_ENCOUNTER ||--o{ ENCOUNTER_STERILIZATION : "traza"
    STERILIZATION_CYCLE ||--o{ ENCOUNTER_STERILIZATION : "usado_en"

    INVOICE ||--|{ INVOICE_LINE : "detalla"
    INVOICE ||--o{ PAYMENT : "saldada_por"
```

## 3. Resumen de Esquemas

| Esquema | Tablas Principales | Responsabilidad |
| :--- | :--- | :--- |
| `security` | `users`, `roles`, `user_roles`, `audit_logs` | Autenticación, RBAC y pista de auditoría encadenada |
| `clinical` | `patients`, `medical_histories`, `procedure_catalog`, `treatment_plans`, `treatment_plan_items`, `clinical_encounters`, `odontogram_entries`, `informed_consents` | HCE del paciente, odontograma, planes y ejecución clínica |
| `scheduling` | `practitioners`, `operatories`, `appointments` | Agenda de profesionales, sillones y prevención de conflictos |
| `inventory` | `consumables`, `consumable_lots`, `sterilization_cycles`, `encounter_sterilizations` | Control de insumos por lote/vencimiento y trazabilidad de autoclave |
| `billing` | `invoices`, `invoice_lines`, `payments` | Facturación detallada, copagos y pagos parciales |

## 4. Estrategia de Indexación y Concurrencia

- **Prevención de Doble Reserva**: Restricciones de exclusión (`EXCLUDE USING gist`) en `scheduling.appointments` sobre `(practitioner_id, tstzrange(starts_at, ends_at))` y `(operatory_id, tstzrange(starts_at, ends_at))` cuando `status NOT IN ('Cancelled', 'NoShow')`.
- **Búsqueda de Pacientes**: Índice único sobre `clinical.patients(national_id_hash)` e índice trigrama (`pg_trgm`) para búsqueda rápida por nombre.
- **Retención de Auditoría**: Particionamiento por rango mensual sobre `security.audit_logs(occurred_at_utc)` para archivado y consultas de cumplimiento ágiles.

Consulta el script completo de PostgreSQL 16 en [schema.sql](database/schema.sql).
