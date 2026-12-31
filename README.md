# Consultorio de Odontología -- Plataforma de Gestión Clínica ERP

<div align="center">

<p><strong>Sistema empresarial integral para consultorios y clínicas odontológicas multi-especialidad</strong></p>

[![Versión](https://img.shields.io/badge/Versión-v2.1.0-164E73?style=for-the-badge)](#estado-del-proyecto)
[![Arquitectura](https://img.shields.io/badge/Arquitectura-Clean%20Architecture%20%2B%20DDD-0F2740?style=for-the-badge)](docs/04-architecture-and-patterns.md)
[![Backend](https://img.shields.io/badge/Backend-.NET%2010%20%7C%20C%23-512BD4?style=for-the-badge)](#stack-tecnológico)
[![Base de Datos](https://img.shields.io/badge/PostgreSQL-16%20%7C%203FN-336791?style=for-the-badge)](docs/06-database-model.md)
[![Frontend](https://img.shields.io/badge/Frontend-TypeScript%20%2B%20Vite-2A7886?style=for-the-badge)](#stack-tecnológico)
[![Seguridad](https://img.shields.io/badge/Seguridad-AES--256--GCM%20%7C%20OTP%20%7C%20ISO%2027001-1C6E55?style=for-the-badge)](docs/05-security-and-compliance.md)
[![Licencia](https://img.shields.io/badge/Licencia-Propietaria%20(Todos%20los%20Derechos%20Reservados)-0F2740?style=for-the-badge)](LICENSE)

[Alcance Clínico](#alcance-del-sistema) | [Arquitectura](#arquitectura-y-flujo-de-datos) | [Ejecución Local](#ejecución-local) | [Documentación](#mapa-de-documentación) | [Base de Datos](#modelo-de-datos) | [Licencia](#licencia-y-propiedad-intelectual)

</div>

---

## Propósito del Proyecto

Plataforma clínica, operativa y financiera diseñada bajo estándares de ingeniería de software empresarial para un **Consultorio de Odontología**, orientada a gestionar procedimientos odontológicos multi-especialidad con trazabilidad clínica completa, control de bioseguridad, autenticación segura, notificaciones automáticas por **WhatsApp** y **correo electrónico**, facturación en **PDF** y auditoría inmutable de Historia Clínica Electrónica (HCE).

## Vista Previa de la Plataforma

![Vista principal de Consultorio de Odontologia](docs/assets/vista-principal-consultorio.jpg)

---

## Alcance del Sistema

| Módulo | Capacidades Principales | Especialidades y Procesos Cubiertos |
| :--- | :--- | :--- |
| **Autenticación y Seguridad** | Inicio de sesión con JWT Bearer (HS256), cifrado `AES-256-GCM` de datos sensibles, recuperación por código de 6 dígitos, bloqueo tras 5 intentos fallidos y protección anti-bot (`HMAC-SHA256`, honeypot, rate limiting y Cloudflare Turnstile opcional) | Hashing `PBKDF2-HMAC-SHA512` (120.000 iteraciones), RBAC por perfil y pista de auditoría inmutable |
| **Historia Clínica y Odontograma** | Registro de pacientes, alertas médicas, consentimiento informado digital y mapa dental interactivo de 32 piezas (ISO 3950 / FDI) | Alergias, patologías crónicas, evolución SOAP firmada e instantáneas clínicas por encuentro |
| **Agenda Verificada, WhatsApp y Correos** | Prevención física de traslapes en base de datos, reserva de pacientes verificada por OTP de 6 dígitos, compromiso de asistencia, límite de 2 citas activas, control de inasistencias, liberación automática de cupos sin confirmar, recordatorios por Meta WhatsApp Cloud API (24h y 2h) y envío dual SMTP (`MailKit`) | Confirmación automática al paciente y notificación operativa al odontólogo asignado; respuestas `CONFIRMAR`, `POSPONER` y `RECHAZAR` vía webhook HMAC-SHA256 |
| **Finanzas y Facturación PDF** | Proyección mensual en tiempo real por valor de consulta, métricas interactivas (`Chart.js`) y generación inmediata de comprobantes en PDF (`jsPDF`) | Pagos por tarjeta, transferencia, efectivo o aseguradora, producción por especialidad y conciliación |
| **Esterilización e Inventario** | Trazabilidad de lotes de autoclave vinculados al encuentro clínico, alertas de vencimiento e indicadores biológicos | Control de caducidad, bioseguridad certificada y seguimiento de insumos clínicos |
| **Atención al Paciente (PQRS)** | Canal institucional de quejas, reclamos, felicitaciones y propuestas de mejora con radicado automático y correo de confirmación | Seguimiento formal con SLA de 3 días hábiles y cumplimiento Ley 1581 de 2012 |

---

## Stack Tecnológico

| Capa | Tecnología | Justificación Técnica |
| :--- | :--- | :--- |
| **Backend API** | **C# / .NET 10** (ASP.NET Core Web API) | Tipado estático estricto, compilación con `/warnaserror`, JWT Bearer, inyección de dependencias nativa y workers en segundo plano |
| **Arquitectura** | **Clean Architecture + Monolito Modular + CQRS** | Inversión de dependencias, aislamiento por contextos delimitados y reglas de negocio encapsuladas en agregados DDD |
| **Persistencia** | **PostgreSQL 16 + EF Core 10 (Npgsql)** | Integridad relacional en 3FN en 5 esquemas en español, restricciones `EXCLUDE USING gist`, triggers de inmutabilidad y concurrencia optimista |
| **Notificaciones** | **MailKit 5.2.1 (SMTP) + Meta WhatsApp Cloud API v21.0** | Despacho real de correos HTML con `STARTTLS`/`SSL` y mensajería transaccional verificada con firma `X-Hub-Signature-256` |
| **Frontend Web** | **HTML5 + CSS3 + TypeScript + Vite** | Diseño clínico de salud (sede El Poblado, Medellín) en modo claro/oscuro, tipografía `Cormorant Garamond` e `Inter`, 9 fotografías clínicas únicas, `Chart.js`, `Lucide Icons`, `simple-icons`, `jsPDF` y `Notyf` |
| **CI/CD** | **GitHub Actions** | 4 pipelines automáticos: Calidad Documental, Migraciones PostgreSQL 16, Backend `.NET 10` + `xUnit` y Frontend `TypeScript`/`Vite` |

---

## Arquitectura y Flujo de Datos

El sistema implementa un **Monolito Modular** con separación estricta de capas donde todas las dependencias apuntan hacia el núcleo del dominio:

```mermaid
flowchart LR
    UI["Presentación\n(REST API .NET 10 / Web TS + Vite)"] --> APP["Aplicación\n(Manejadores CQRS / Puertos)"]
    APP --> DOM["Dominio\n(Agregados / Reglas RN-01..RN-08)"]
    INF["Infraestructura\n(PostgreSQL 16 / JWT / SMTP MailKit / WhatsApp)"] --> APP
    INF --> DOM
```

### Estándares de Ingeniería Aplicados

- **Ingeniería de Requisitos**: ISO/IEC/IEEE 29148 (trazabilidad completa entre requisitos, casos de uso, tablas y pruebas).
- **Calidad de Software**: ISO/IEC 25010 (rendimiento, fiabilidad, seguridad, mantenibilidad, usabilidad y portabilidad).
- **Seguridad de la Información**: ISO/IEC 27001 y OWASP ASVS Nivel 2 (JWT HS256, `PBKDF2-HMAC-SHA512`, RBAC, validación HMAC-SHA256, cabeceras CSP/HSTS y auditoría inmutable).
- **Principios y Patrones**: SOLID, Domain-Driven Design (DDD), Aggregate Root, Unit of Work, Ports & Adapters, Strategy, State y Factory Method.

---

## Ejecución Local

1. **Configurar variables de entorno**:

   Copia `.env.example` a `.env` y define las credenciales de PostgreSQL, clave JWT, servidor SMTP (`Correo__UsarModoReal=true` para envíos reales) y Meta WhatsApp Cloud API.

2. **Levantar PostgreSQL 16 con migraciones y semillas**:

   ```bash
   docker compose up -d
   ```

3. **Compilar y ejecutar el Backend `.NET 10`**:

   ```bash
   dotnet build ClinicaDental.slnx --configuration Release /warnaserror
   dotnet test ClinicaDental.slnx --configuration Release
   dotnet run --project src/ClinicaDental.Api
   ```

4. **Compilar y ejecutar el Frontend (`TypeScript + Vite`)**:

   ```bash
   cd src/web
   npm install
   npm run typecheck
   npm run dev
   ```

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
| 19 | [Autenticación JWT y Correos](docs/17-autenticacion-y-correos-citas.md) | Flujo JWT, hashing PBKDF2-SHA512 y envío dual SMTP (`MailKit`) | Seguridad y Notificaciones |

---

## Modelo de Datos

La base de datos separa los contextos en cinco esquemas lógicos dentro de PostgreSQL 16: `seguridad`, `clinica`, `agenda`, `inventario` y `facturacion`, con máquina de estados clínica (`Programada` -> `Confirmada` -> `EnSala` -> `EnAtencion` -> `Completada`).

<details>
<summary>Ver estructura completa del repositorio</summary>

```text
.
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── workflows/
│   │   ├── ci-backend.yml
│   │   ├── ci-database.yml
│   │   ├── ci-frontend.yml
│   │   └── ci-quality-gates.yml
│   └── PULL_REQUEST_TEMPLATE.md
├── database/
│   ├── init/
│   ├── migrations/        # 001..012 migraciones modulares PostgreSQL 16
│   └── seeds/             # 001..004 roles, operatorios, procedimientos y odontólogos
├── docs/
│   ├── api/openapi.yaml
│   ├── assets/vista-principal-consultorio.jpg
│   ├── database/schema.sql
│   └── 00..17 documentos técnicos ISO / C4 / UML / Seguridad
├── src/
│   ├── ClinicaDental.Dominio/
│   ├── ClinicaDental.Aplicacion/
│   ├── ClinicaDental.Infraestructura/
│   ├── ClinicaDental.Api/
│   └── web/               # Portal HTML5 / CSS3 / TypeScript + Vite
├── tests/
│   └── ClinicaDental.Dominio.Pruebas/
├── ClinicaDental.slnx
├── CONTRIBUTING.md
├── docker-compose.yml
├── LICENSE
└── README.md
```

</details>

---

## Flujo de Trabajo y Calidad

El repositorio opera bajo **GitFlow** y **Commits Atómicos** bajo la especificación **Conventional Commits**, validados continuamente por GitHub Actions:

```mermaid
gitGraph
    commit id: "chore(repo): base"
    branch develop
    checkout develop
    branch feat/modulo-clinico
    commit id: "feat(bd): migracion sql"
    commit id: "feat(api): casos de uso"
    commit id: "test(dominio): xunit"
    checkout develop
    merge feat/modulo-clinico
    checkout main
    merge develop tag: "v1.9.0-footer-pqrs-navbar"
```

Consulta las reglas de ramas, formato de commits y lista de verificación de Pull Requests en [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Estado del Proyecto

| Fase | Estado | Entregable |
| :--- | :--- | :--- |
| **Fase 1: Ingeniería y Documentación** | Completada | SRS, Casos de Uso, Arquitectura C4, Seguridad, Modelo ER y OpenAPI v3.0 |
| **Fase 2: Base de Datos PostgreSQL 16** | Completada | 12 migraciones modulares, 4 semillas, triggers de inmutabilidad, tabla PQRS, verificaciones OTP y CI PostgreSQL |
| **Fase 3: Backend .NET 10 + WhatsApp + SMTP** | Completada | Clean Architecture, JWT Bearer, cifrado AES-256-GCM, protección anti-bot/antifraude, Meta WhatsApp Cloud API, MailKit SMTP y pruebas xUnit |
| **Fase 4: Portal Web y Panel Clínico** | Completada | HTML5/CSS3/TypeScript + Vite, diseño clínico de salud (Medellín), `Cormorant Garamond` + `Inter`, modo oscuro, reserva verificada OTP, `Chart.js`, `Lucide Icons`, `jsPDF` y `Notyf` |
| **Fase 5: Gobierno, PQRS y Licenciamiento** | Completada | Pie institucional con redes sociales, canal PQRS persistido en PostgreSQL y licencia propietaria oficial |
| **Fase 6: Seguridad Anti-Bot y Asistencia (`v2.1.0`)** | Completada | Desafío humano HMAC-SHA256, honeypot, rate limiting por IP, OTP de 6 dígitos en citas, límite por paciente, control de inasistencias y liberación automática de cupos sin confirmar |

---

## Licencia y Propiedad Intelectual

Copyright &copy; 2026 **Jhon Anderson Moreno**. Todos los derechos reservados.

Este software es **propiedad exclusiva de Jhon Anderson Moreno** y se distribuye bajo una **Licencia de Software Propietario** únicamente para fines de evaluación técnica y portafolio. Queda prohibida su copia, redistribución, modificación o uso comercial sin autorización previa y por escrito del propietario.

Consulta los términos completos en el archivo [LICENSE](LICENSE).
