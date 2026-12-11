# Arquitectura del Frontend y Mapa de Navegación por Rol

## 1. Principios de Diseño Frontend

- **Stack**: HTML5 semántico, CSS3 modular con Custom Properties (Design Tokens) y TypeScript estricto (`strict: true`).
- **Accesibilidad (WCAG 2.1 AA)**: Contraste mínimo 4.5:1, atributos ARIA en el odontograma interactivo y atajos de teclado para registro rápido durante consulta.
- **Seguridad en Cliente**: Tokens JWT almacenados únicamente en memoria o cookies `HttpOnly; Secure; SameSite=Strict`, sanitización de contenido y prevención XSS mediante escape estricto en DOM.

## 2. Estructura de Módulos Frontend

```text
src/web/
├── assets/styles/        # Tokens CSS, layout grid clínico y estilos de impresión
├── core/                 # Cliente HTTP Tipado, Guardias RBAC, Router SPA
├── components/           # Odontograma SVG, Periodontograma, Modal de Consentimiento
└── modules/              # Vistas por contexto (auth, patients, scheduling, clinical, billing, inventory)
```

## 3. Mapa de Navegación y Rutas por Rol

| Ruta | Vista / Propósito | Admin | Odontólogo | Auxiliar | Recepción | Facturación |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| `/auth/login` | Inicio de sesión y verificación MFA | Público | Público | Público | Público | Público |
| `/dashboard` | Panel operativo según rol autenticado | Si | Si | Si | Si | Si |
| `/patients` | Directorio y búsqueda de pacientes | Si | Si | Si | Si | Si |
| `/patients/new` | Registro de paciente nuevo (UC-01) | Si | Si | No | Si | No |
| `/patients/:id/ehr` | Resumen HCE, alertas médicas y anamnesis | Si | Si | Si | No | No |
| `/patients/:id/odontogram` | Odontograma FDI interactivo e historial | Si | Si | Lectura | No | No |
| `/patients/:id/periodontogram` | Periodontograma de 6 sitios por diente | Si | Si | Lectura | No | No |
| `/patients/:id/treatment-plans` | Presupuestos y fases de tratamiento | Si | Si | No | Lectura | Lectura |
| `/scheduling/calendar` | Agenda diaria/semanal por sillón y profesional | Si | Si | Si | Si | Lectura |
| `/clinical/encounters/:id` | Atención activa, notas SOAP, firma y addendums | No | Si | Asistencia | No | No |
| `/clinical/consents/:id` | Captura de firma de consentimiento informado | No | Si | Si | Si | No |
| `/inventory/consumables` | Existencias, lotes y alertas de vencimiento | Si | Lectura | Si | No | No |
| `/inventory/sterilization` | Registro y consulta de ciclos de autoclave | Si | Lectura | Si | No | No |
| `/billing/invoices` | Emisión y seguimiento de facturas | Si | No | No | Si | Si |
| `/billing/payments` | Registro de pagos mixtos, abonos y caja | Si | No | No | Si | Si |
| `/admin/procedures` | Catálogo maestro de procedimientos y tarifas | Si | No | No | No | Lectura |
| `/admin/users` | Gestión de usuarios, roles RBAC y licencias | Si | No | No | No | No |
| `/admin/audit-logs` | Visor inmutable de pista de auditoría | Si | No | No | No | No |
