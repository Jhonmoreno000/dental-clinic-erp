# Arquitectura de Software, Principios SOLID y Patrones de Diseño

## 1. Estilo Arquitectónico: Clean Architecture + Monolito Modular

El sistema adopta una arquitectura de **Monolito Modular** bajo las reglas de **Clean Architecture** y **Domain-Driven Design (DDD)**. Cada capacidad del negocio se aísla en un módulo cohesivo con contratos públicos explícitos y persistencia privada.

### 1.1 Contextos Delimitados (Módulos)

1. **Clínico (`Clinical`)**: HCE del paciente, anamnesis, alergias, odontograma FDI, periodontograma, consentimientos informados, encuentros clínicos y prescripciones.
2. **Agenda (`Scheduling`)**: Odontólogos, sillones operatorios, reglas de disponibilidad y citas.
3. **Facturación (`Billing`)**: Tarifario de procedimientos, facturas, pagos y reclamaciones a aseguradoras.
4. **Inventario (`Inventory`)**: Consumibles, control por lote/vencimiento y ciclos de esterilización en autoclave.
5. **Identidad y Auditoría (`Security`)**: Usuarios, roles, permisos y pista de auditoría inmutable.

### 1.2 Regla de Dependencia entre Capas

Las dependencias apuntan estrictamente hacia el interior, hacia la capa de Dominio:

```text
Presentación (Web API / UI HTML5-TS)
        |
        v
Aplicación (Handlers CQRS, Validadores, DTOs, Puertos)
        |
        v
Dominio (Entidades, Value Objects, Agregados, Eventos de Dominio, Políticas)
        ^
        |
Infraestructura (EF Core / PostgreSQL, Cifrado, Almacenamiento, Notificaciones)
```

- **Capa de Dominio**: Cero dependencias de frameworks externos. Contiene invariantes puras del negocio (ej. un encuentro clínico invasivo no puede firmarse sin consentimiento informado).
- **Capa de Aplicación**: Orquesta los casos de uso mediante comandos y consultas CQRS, definiendo interfaces de repositorios y servicios (puertos).
- **Capa de Infraestructura**: Implementa los puertos definidos por Aplicación (adaptadores).
- **Capa de Presentación**: Controladores REST delgados y vistas en HTML5 semántico, CSS3 y TypeScript.

## 2. Principios SOLID Aplicados

| Principio | Aplicación Concreta en Dental Clinic ERP |
| :--- | :--- |
| **Responsabilidad Única (SRP)** | `CreateAppointmentCommandHandler` solo orquesta el agendamiento; `AppointmentConflictPolicy` evalúa colisiones; `AuditLogInterceptor` registra telemetría de persistencia. |
| **Abierto/Cerrado (OCP)** | `IInvoicePricingStrategy` permite incorporar nuevas reglas de copago de aseguradoras o descuentos sin modificar la lógica central de `InvoiceAggregate`. |
| **Sustitución de Liskov (LSP)** | Cualquier implementación de `IStorageProvider` (volumen cifrado local o almacenamiento de objetos compatible con S3) es intercambiable para radiografías sin afectar a los consumidores. |
| **Segregación de Interfaces (ISP)** | Separación entre `IPatientReadRepository` (proyecciones ligeras con Dapper) e `IPatientWriteRepository` (rastreo completo de agregados), evitando dependencias innecesarias en consultas. |
| **Inversión de Dependencias (DIP)** | Los casos de uso dependen de abstracciones (`IUnitOfWork`, `IEncryptionService`, `ISterilizationValidator`) y no de clases concretas de PostgreSQL o KMS. |

## 3. Patrones de Diseño Empresariales y GoF

- **Aggregate Root y Repository**: `TreatmentPlan`, `ClinicalEncounter`, `Invoice` y `Appointment` actúan como raíces de agregado garantizando consistencia transaccional.
- **Unit of Work + Patrón Outbox**: Los eventos de dominio (ej. `ProcedureCompletedDomainEvent`) se persisten en la misma transacción PostgreSQL que el agregado y se despachan de forma asíncrona hacia facturación e inventario.
- **CQRS (Segregación de Responsabilidad de Comandos y Consultas)**: Los comandos mutan estado mediante agregados EF Core; las consultas complejas (agenda diaria, historial del odontograma, reportes) usan proyecciones SQL/Dapper optimizadas.
- **Patrón Strategy**: Reglas de validación específicas por especialidad odontológica (ej. validación de conductos en endodoncia, seguimiento de aparatología en ortodoncia) y reglas tarifarias.
- **Máquina de Estados / Patrón State**: Ciclo de vida de citas (`Scheduled -> Confirmed -> CheckedIn -> InProgress -> Completed`) y de facturas (`Draft -> Issued -> PartiallyPaid -> Paid -> Voided`).
- **Factory Method**: `ConsentDocumentFactory` genera plantillas de consentimiento informado específicas por procedimiento con metadatos del paciente y del profesional.

## 4. Registros de Decisión de Arquitectura (ADRs)

### ADR-001: Monolito Modular frente a Microservicios

- **Contexto**: Un ERP odontológico exige transacciones ACID estrictas entre historia clínica, descuento de inventario y facturación, operado por un equipo de ingeniería focalizado.
- **Decisión**: Adoptar un Monolito Modular con aislamiento por esquemas en PostgreSQL (`clinical`, `scheduling`, `billing`, `inventory`, `security`).
- **Consecuencias**: Elimina la complejidad de transacciones distribuidas preservando fronteras limpias para una eventual extracción futura.

### ADR-002: Instantáneas Inmutables Versionadas del Odontograma

- **Contexto**: La auditoría médico-legal requiere reconstruir el estado dental exacto en cualquier fecha histórica.
- **Decisión**: Almacenar las actualizaciones del odontograma como instantáneas de solo inserción vinculadas a `ClinicalEncounter`, sin sobrescribir estados clínicos previos.
- **Consecuencias**: Garantiza trazabilidad clínica total y simplifica la reconstrucción ante auditorías legales.
