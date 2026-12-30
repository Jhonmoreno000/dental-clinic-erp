# Índice General de Documentación

Este índice centraliza el cuerpo documental oficial de **Dental Clinic ERP** y establece la guía de lectura recomendada según el perfil técnico u operativo.

## Mapa Maestro de Documentación

| # | Documento | Categoría | Estándar / Enfoque |
| :-: | :--- | :--- | :--- |
| 00 | [Índice General de Documentación](00-indice-documentacion.md) | Gobierno | Navegación documental |
| 01 | [Glosario del Dominio](01-glossary.md) | Dominio | DDD Ubiquitous Language |
| 02 | [Especificación de Requisitos (SRS)](02-srs-requirements.md) | Requisitos | ISO/IEC/IEEE 29148 e ISO 25010 |
| 03 | [Especificación de Casos de Uso](03-use-cases.md) | Requisitos | Flujos y excepciones |
| 04 | [Arquitectura, SOLID y Patrones](04-architecture-and-patterns.md) | Arquitectura | Clean Architecture, SOLID y ADRs |
| 05 | [Seguridad y Cumplimiento Normativo](05-security-and-compliance.md) | Seguridad | ISO 27001, OWASP ASVS L2 y STRIDE |
| 06 | [Modelo de Base de Datos (3FN y DER)](06-database-model.md) | Datos | PostgreSQL 16 y 3FN |
| 07 | [Modelo de Negocio Clínico](07-modelo-negocio-clinico.md) | Negocio | Operación multi-especialidad y tarifas |
| 08 | [Modelo C4 y Diagrama de Clases](08-arquitectura-c4-y-clases.md) | Arquitectura | C4 Model y UML Backend `.NET 10` |
| 09 | [Diagramas de Secuencia](09-diagramas-secuencia.md) | Arquitectura | Flujos síncronos y asíncronos |
| 10 | [Arquitectura Frontend y Rutas por Rol](10-arquitectura-frontend-y-rutas.md) | Frontend | HTML5/CSS3/TS, RBAC y rutas |
| 11 | [Motor Clínico y Reglas de Negocio](11-motor-clinico-y-reglas-negocio.md) | Dominio | Invariantes odontológicas y BDD |
| 12 | [Manual Técnico de Instalación y Despliegue](12-manual-tecnico-despliegue.md) | Operaciones | Docker, PostgreSQL y CI/CD |
| 13 | [Plan Maestro de Pruebas y Carga](13-plan-maestro-pruebas.md) | Calidad (QA) | ISO 25010, xUnit, Playwright y k6 |
| 14 | [Catálogo Maestro de Procedimientos](14-catalogo-procedimientos-odontologicos.md) | Dominio | 9 especialidades odontológicas |
| 15 | [Matriz de Trazabilidad Completa](15-matriz-trazabilidad.md) | Calidad (QA) | RF -> UC -> BD -> API -> Pruebas |
| 16 | [Manual de Usuario por Rol](16-manual-usuario.md) | Operación | Guías operativas de clínica |
| 17 | [Esquema DDL PostgreSQL 16](database/schema.sql) | Datos | DDL ejecutable en 5 esquemas |
| 18 | [Contrato de Interfaz OpenAPI v3.0](api/openapi.yaml) | API | Especificación REST formal |
| 19 | [Autenticación JWT y Correos de Citas](17-autenticacion-y-correos-citas.md) | Seguridad / Notificaciones | JWT Bearer, PBKDF2-SHA512 y SMTP MailKit |

## Rutas de Lectura por Perfil

- **Arquitecto / Tech Lead**: `02` -> `04` -> `08` -> `09` -> `05` -> `15`
- **Ingeniero Backend (.NET 10)**: `01` -> `04` -> `08` -> `11` -> `17` -> `18`
- **Ingeniero de Datos (DBA)**: `06` -> `17` -> `05` -> `14`
- **Ingeniero Frontend (HTML5/CSS3/TS)**: `10` -> `03` -> `18` -> `16`
- **Ingeniero QA / Seguridad**: `02` -> `05` -> `11` -> `13` -> `15`
