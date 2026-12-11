# Plan Maestro de Pruebas y Rendimiento (ISO/IEC 25010)

## 1. Pirámide y Niveles de Prueba

| Nivel | Herramienta | Cobertura Objetivo | Alcance |
| :--- | :--- | :--- | :--- |
| **Pruebas Unitarias** | `xUnit` + `FluentAssertions` | >= 85% en `Domain` y `Application` | Invariantes de agregados, cálculo de facturas, validaciones FDI, reglas FEFO |
| **Pruebas de Integración** | `Testcontainers` (PostgreSQL 16) | 100% de repositorios y restricciones | Prevención de traslapes `EXCLUDE USING gist`, transacciones Outbox y auditoría |
| **Pruebas E2E / UI** | `Playwright` | Flujos críticos `UC-01` a `UC-06` | Navegación por rol, odontograma interactivo y accesibilidad WCAG 2.1 AA |
| **Pruebas de Seguridad** | `OWASP ZAP` + Roslyn Analyzers | Cero hallazgos Críticos/Altos | Control RBAC, inyección SQL, XSS, expiración JWT y denegación por defecto |
| **Pruebas de Carga** | `k6` | p95 <= 250 ms (200 VUs) | Lectura de agenda diaria, búsqueda de pacientes y registro de citas |

## 2. Escenarios de Carga y Rendimiento (`k6`)

- **Escenario 1 (Carga Sostenida de Clínica)**: 200 usuarios virtuales concurrentes durante 10 minutos ejecutando 60% consultas de agenda/HCE, 25% creación de citas y 15% facturación.
- **Escenario 2 (Pico de Apertura Matutina)**: Rampa de 0 a 300 usuarios en 60 segundos simulando recepción simultánea de pacientes; tasa de error permitida < 0.1%.

## 3. Criterios de Aceptación para Liberación (Release Gate)

1. 100% de pruebas unitarias y de integración en verde dentro de GitHub Actions.
2. Cero advertencias de compilación (`/warnaserror`).
3. Cumplimiento de p95 <= 250 ms en el perfil de carga sostenida.
4. Cero vulnerabilidades de severidad Alta o Crítica abiertas.
