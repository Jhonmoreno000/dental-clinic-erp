# Dental Clinic ERP -- Plataforma de Gestión Clínica Odontológica

<div align="center">

<p><strong>Sistema empresarial integral para consultorios y clínicas odontológicas multi-especialidad</strong></p>

[![Estado](https://img.shields.io/badge/Estado-Fase%20Documentación%20v0.1.1-0A66C2?style=for-the-badge)](#estado-del-proyecto)
[![Arquitectura](https://img.shields.io/badge/Arquitectura-Clean%20Architecture%20%2B%20DDD-1E293B?style=for-the-badge)](docs/04-architecture-and-patterns.md)
[![Backend](https://img.shields.io/badge/Backend-.NET%2010%20%7C%20C%23-512BD4?style=for-the-badge)](#stack-tecnológico)
[![Base de Datos](https://img.shields.io/badge/PostgreSQL-16%20%7C%203FN-336791?style=for-the-badge)](docs/06-database-model.md)
[![Seguridad](https://img.shields.io/badge/Seguridad-ISO%2027001%20%7C%20OWASP%20ASVS-0F766E?style=for-the-badge)](docs/05-security-and-compliance.md)

[Alcance Clínico](#alcance-del-sistema) | [Arquitectura](#arquitectura-y-flujo-de-datos) | [Documentación](#mapa-de-documentación) | [Base de Datos](#modelo-de-datos) | [Flujo Git](#flujo-de-trabajo-y-calidad)

</div>

---

## Propósito del Proyecto

Plataforma clínica, operativa y financiera diseñada bajo estándares de ingeniería de software empresarial para **AURA Dental Studio**, orientada a gestionar todos los procedimientos de un consultorio odontológico con trazabilidad clínica completa, control de infecciones, cumplimiento normativo y auditoría inmutable de Historia Clínica Electrónica (HCE).

## Vista Previa de la Plataforma

![Vista principal de AURA Dental Studio](docs/assets/vista-principal-aura.jpg)

---

## Alcance del Sistema

| Módulo | Capacidades Principales | Especialidades y Procesos Cubiertos |
| :--- | :--- | :--- |
| **Historia Clínica (HCE)** | Registro de pacientes, anamnesis médica, alertas sistémicas y consentimiento informado digital | Alergias, patologías crónicas, medicación actual y firma electrónica previa a procedimientos invasivos |
| **Odontograma y Periodontograma** | Diagrama dental bajo norma ISO 3950 (FDI) con instantáneas inmutables por encuentro clínico | Odontología general, periodoncia (6 sitios por diente), endodoncia y metadata radiográfica (SHA-256) |
| **Planes de Tratamiento** | Presupuestos por fases clínicas vinculados a hallazgos del odontograma y catálogo estandarizado | Operatoria, endodoncia, cirugía oral, implantología, ortodoncia, prostodoncia y odontopediatría |
| **Agenda y Sillones** | Asignación de odontólogos y unidades dentales con prevención física de traslapes en base de datos | Máquina de estados (`Scheduled` -> `Confirmed` -> `CheckedIn` -> `InProgress` -> `Completed`) |
| **Esterilización e Inventario** | Trazabilidad de lotes de autoclave vinculados al encuentro clínico y descuento de insumos | Control de caducidad, lotes por SKU, indicadores biológicos y stock mínimo |
| **Facturación y Seguros** | Facturación detallada por procedimiento ejecutado, copagos de aseguradoras y pagos mixtos | Pagos parciales, múltiples métodos de pago y conciliación contable |

---

## Stack Tecnológico

| Capa | Tecnología | Justificación Técnica |
| :--- | :--- | :--- |
| **Backend API** | **C# / .NET 10** (ASP.NET Core Web API) | Tipado estático estricto, alto rendimiento, inyección de dependencias nativa y soporte empresarial LTS |
| **Arquitectura** | **Clean Architecture + Monolito Modular + CQRS** | Inversión de dependencias, aislamiento por contextos delimitados y transacciones ACID consistentes |
| **Persistencia** | **PostgreSQL 16 + EF Core + Dapper** | Integridad relacional en 3FN, restricciones `EXCLUDE USING gist`, `JSONB` clínico y concurrencia optimista |
| **Frontend** | **HTML5 Semántico + CSS3 + TypeScript** | Interfaz accesible (WCAG 2.1 AA), ligera y optimizada para registro clínico rápido por teclado |
| **CI/CD** | **GitHub Actions** | Validación automática de commits convencionales, linting documental y compilación en modo Release |

---

## Arquitectura y Flujo de Datos

El sistema implementa un **Monolito Modular** con separación estricta de capas donde todas las dependencias apuntan hacia el núcleo del dominio:

```mermaid
flowchart LR
    UI["Presentación\n(REST API / HTML5-TS)"] --> APP["Aplicación\n(CQRS Handlers / Puertos)"]
    APP --> DOM["Dominio\n(Entidades / Agregados / Eventos)"]
    INF["Infraestructura\n(PostgreSQL / Cifrado / Almacenamiento)"] --> APP
    INF --> DOM
```

### Estándares de Ingeniería Aplicados

- **Ingeniería de Requisitos**: ISO/IEC/IEEE 29148 (trazabilidad completa entre requisitos y casos de uso).
- **Calidad de Software**: ISO/IEC 25010 (rendimiento, fiabilidad, seguridad, mantenibilidad, usabilidad y portabilidad).
- **Seguridad de la Información**: ISO/IEC 27001 y OWASP ASVS Nivel 2 (Argon2id, MFA, RBAC, cifrado AES-256-GCM y auditoría encadenada por SHA-256).
- **Principios y Patrones**: SOLID, Domain-Driven Design (DDD), Aggregate Root, Unit of Work + Outbox, Strategy, State y Factory Method.

---

## Mapa de Documentación

El cuerpo documental oficial está estructurado en `docs/` (consulta el [Índice General de Documentación](docs/00-indice-documentacion.md) para rutas de lectura por perfil):

| # | Documento | Contenido | Norma / Enfoque |
| :-: | :--- | :--- | :--- |
| 00 | [Índice General](docs/00-indice-documentacion.md) | Mapa maestro y rutas de lectura por perfil técnico | Gobierno Documental |
| 01 | [Glosario del Dominio](docs/01-glossary.md) | Lenguaje ubicuo oficial del dominio odontológico | DDD Ubiquitous Language |
| 02 | [Especificación de Requisitos (SRS)](docs/02-srs-requirements.md) | Requisitos funcionales (`FR-01`..`FR-16`) y no funcionales (`NFR-01`..`NFR-07`) | ISO/IEC/IEEE 29148 e ISO 25010 |
| 03 | [Especificación de Casos de Uso](docs/03-use-cases.md) | Flujos clínicos y operativos (`UC-01`..`UC-06`) con precondiciones y excepciones | Trazabilidad SRS |
| 04 | [Arquitectura, SOLID y Patrones](docs/04-architecture-and-patterns.md) | Capas, contextos delimitados, SOLID aplicado y ADRs | Clean Architecture y GoF |
| 05 | [Seguridad y Cumplimiento](docs/05-security-and-compliance.md) | Clasificación PHI/PII, matriz RBAC, auditoría inmutable y modelo STRIDE | ISO 27001 y OWASP ASVS L2 |
| 06 | [Modelo de Base de Datos](docs/06-database-model.md) | Modelo en 3FN, diagrama ER, particionamiento e indexación | PostgreSQL 16 |
| 07 | [Modelo de Negocio Clínico](docs/07-modelo-negocio-clinico.md) | 9 especialidades odontológicas, tarifación, aseguradoras y KPIs | Operación Clínica |
| 08 | [Modelo C4 y Clases Backend](docs/08-arquitectura-c4-y-clases.md) | Diagramas C4 (niveles 1-3) y modelo de clases del dominio `.NET 10` | C4 Model y UML |
| 09 | [Diagramas de Secuencia](docs/09-diagramas-secuencia.md) | Secuencias temporales de agendamiento, clínica y facturación | UML Sequence |
| 10 | [Frontend y Rutas por Rol](docs/10-arquitectura-frontend-y-rutas.md) | Arquitectura HTML5/CSS3/TS y matriz de rutas protegidas por rol | WCAG 2.1 AA y RBAC |
| 11 | [Motor Clínico y Reglas BDD](docs/11-motor-clinico-y-reglas-negocio.md) | Reglas `RN-01`..`RN-08`, máquina de estados y escenarios Gherkin | BDD / DDD |
| 12 | [Manual Técnico y Despliegue](docs/12-manual-tecnico-despliegue.md) | Requisitos, variables de entorno, Docker y despliegue continuo | DevOps / CI-CD |
| 13 | [Plan Maestro de Pruebas](docs/13-plan-maestro-pruebas.md) | Estrategia de pruebas unitarias, integración, seguridad y carga `k6` | ISO/IEC 25010 |
| 14 | [Catálogo de Procedimientos](docs/14-catalogo-procedimientos-odontologicos.md) | Catálogo maestro por especialidad con duración y consentimiento | Dominio Odontológico |
| 15 | [Matriz de Trazabilidad](docs/15-matriz-trazabilidad.md) | Trazabilidad `FR` -> `UC` -> `Tablas BD` -> `API` -> `Pruebas` | Auditoría QA |
| 16 | [Manual de Usuario por Rol](docs/16-manual-usuario.md) | Guía operativa para Recepción, Odontólogo, Auxiliar y Facturación | Operación Clínica |
| 17 | [Esquema DDL PostgreSQL 16](docs/database/schema.sql) | Script SQL ejecutable con 5 esquemas aislados y restricciones `EXCLUDE` | DDL de Producción |
| 18 | [Contrato OpenAPI v3.0](docs/api/openapi.yaml) | Especificación formal de endpoints REST, parámetros y respuestas HTTP | OpenAPI 3.0.3 |

---

## Modelo de Datos

La base de datos separa los contextos en cinco esquemas lógicos dentro de PostgreSQL 16: `security`, `clinical`, `scheduling`, `inventory` y `billing`.

<details>
<summary>Ver estructura completa del repositorio</summary>

```text
.
├── .github/
│   ├── ISSUE_TEMPLATE/
│   │   ├── bug_report.md
│   │   └── feature_request.md
│   ├── workflows/
│   │   ├── ci-backend.yml
│   │   └── ci-quality-gates.yml
│   └── PULL_REQUEST_TEMPLATE.md
├── docs/
│   ├── database/
│   │   └── schema.sql
│   ├── 01-glossary.md
│   ├── 02-srs-requirements.md
│   ├── 03-use-cases.md
│   ├── 04-architecture-and-patterns.md
│   ├── 05-security-and-compliance.md
│   └── 06-database-model.md
├── .editorconfig
├── .gitattributes
├── .gitignore
├── .markdownlint.json
├── CONTRIBUTING.md
└── README.md
```

</details>

---

## Flujo de Trabajo y Calidad

El repositorio opera bajo **GitFlow** y **Commits Atómicos** (un cambio lógico por commit, sin commits monolíticos, y con validación automática mediante GitHub Actions):

```mermaid
gitGraph
    commit id: "chore(repo): base"
    branch develop
    checkout develop
    branch docs/srs
    commit id: "docs(srs): iso-29148"
    commit id: "docs(uc): casos de uso"
    checkout develop
    merge docs/srs
    checkout main
    merge develop tag: "v0.1.1-docs"
```

Consulta las reglas de ramas, formato de commits y lista de verificación de Pull Requests en [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Estado del Proyecto

| Fase | Estado | Entregable |
| :--- | :--- | :--- |
| **Fase 1: Ingeniería y Documentación** | Completada | SRS, Casos de Uso, Arquitectura C4, Seguridad, Modelo ER y OpenAPI v3.0 |
| **Fase 2: Base de Datos PostgreSQL 16** | Completada | 9 migraciones modulares, semillas, triggers de inmutabilidad y CI PostgreSQL |
| **Fase 3: Backend .NET 10 + WhatsApp** | Completada | Clean Architecture, EF Core, Meta WhatsApp Cloud API, worker y pruebas xUnit |
| **Fase 4: Frontend AURA Dental Studio** | Completada | HTML5/CSS3/TypeScript + Vite, Glassmorphism, Chart.js, Lucide Icons y facturas jsPDF |
