# Dental Clinic ERP and Clinical Management System

Enterprise-grade clinical, operational, and financial management platform designed for multi-specialty dental clinics. The system enforces strict clinical traceability, ISO-aligned software engineering standards, Clean Architecture boundaries, and defense-in-depth security controls for Electronic Health Records (EHR).

## System Scope

The platform supports end-to-end clinical workflows across all dental specialties:

- **Patient Administration and EHR**: Demographics, medical history, allergies, systemic alerts, and digital informed consent.
- **Clinical Charting**: Interactive FDI-notation odontogram, periodontogram, diagnostic findings, and radiographic attachment metadata.
- **Treatment Planning and Procedures**: Multi-phase treatment plans across general dentistry, endodontics, periodontics, orthodontics, oral surgery, prosthodontics, and pediatric dentistry.
- **Scheduling and Chair Management**: Practitioner availability, operatory/chair allocation, appointment lifecycle, and automated reminders.
- **Billing, Insurance, and Payments**: Itemized procedure invoicing, partial payments, insurance claim tracking, and fiscal receipts.
- **Inventory and Sterilization**: Dental consumable stock tracking, lot/expiration control, and autoclave sterilization cycle logs.

## Target Technology Stack

| Layer | Technology | Rationale |
| :--- | :--- | :--- |
| **Backend API** | C# / .NET 10 (ASP.NET Core Web API) | Strong static typing, high throughput, native DI, long-term enterprise support |
| **Architecture** | Clean Architecture + Modular Monolith + CQRS | Strict dependency inversion, domain isolation, and clear bounded contexts |
| **Persistence** | PostgreSQL 16 + Entity Framework Core + Dapper | ACID compliance, relational integrity, JSONB for clinical charting, and row-level concurrency |
| **Frontend** | Semantic HTML5, Modern CSS3, TypeScript | Zero-bloat standards-compliant UI with accessible clinical charting |
| **CI/CD** | GitHub Actions | Automated commit validation, documentation linting, and build/test gates |

## Engineering Standards and Compliance

- **Requirements Engineering**: ISO/IEC/IEEE 29148
- **Software Quality Model**: ISO/IEC 25010
- **Information Security**: ISO/IEC 27001 and OWASP ASVS Level 2
- **Design Principles**: SOLID, Domain-Driven Design (DDD), and Gang of Four (GoF) Patterns

## Documentation Index

1. [Domain Glossary (Ubiquitous Language)](docs/01-glossary.md)
2. [Software Requirements Specification (SRS)](docs/02-srs-requirements.md)
3. [Use Case Specifications](docs/03-use-cases.md)
4. [Architecture, SOLID, and Design Patterns](docs/04-architecture-and-patterns.md)
5. [Security Architecture and Compliance](docs/05-security-and-compliance.md)
6. [Database Model and Normalization](docs/06-database-model.md)
7. [PostgreSQL DDL Schema](docs/database/schema.sql)

## Repository Structure

```text
.
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── workflows/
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
├── CONTRIBUTING.md
└── README.md
```

## Branching and Contribution Workflow

This repository follows **GitFlow** and **Conventional Commits**. All work must be performed on dedicated feature, documentation, or fix branches and integrated via pull requests into `develop`. See [CONTRIBUTING.md](CONTRIBUTING.md) for commit granularity and review rules.
