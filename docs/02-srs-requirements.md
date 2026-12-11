# Especificación de Requisitos de Software (SRS)

Alineado con **ISO/IEC/IEEE 29148** (Ingeniería de sistemas y software -- Ingeniería de requisitos) e **ISO/IEC 25010** (Requisitos y evaluación de calidad de productos de software).

## 1. Propósito y Alcance

Este documento especifica los requisitos funcionales y no funcionales del sistema Dental Clinic ERP. Constituye la línea base contractual para la arquitectura, diseño de base de datos, implementación y pruebas de verificación.

## 2. Roles de Usuario (Actores)

| ID Rol | Nombre del Rol | Responsabilidades |
| :--- | :--- | :--- |
| **ACT-01** | Administrador de Clínica | Configuración del sistema, gestión de usuarios/roles, catálogo de procedimientos, control financiero y revisión de auditoría. |
| **ACT-02** | Odontólogo / Especialista | Examen clínico, registro de odontograma/periodontograma, planificación de tratamientos, ejecución de procedimientos y prescripciones. |
| **ACT-03** | Higienista / Auxiliar Dental | Registro preliminar, control de ciclos de esterilización, preparación del operatorio e instrucciones post-operatorias. |
| **ACT-04** | Recepcionista / Admisiones | Registro de pacientes, programación de citas, control de ingreso/egreso y recaudo en caja. |
| **ACT-05** | Coordinador de Facturación y Seguros | Conciliación de facturas, radicación ante aseguradoras y gestión de planes de pago. |

## 3. Requisitos Funcionales

### 3.1 Administración de Pacientes e Historia Clínica Electrónica (HCE)

- **FR-01 (Registro de Pacientes)**: El sistema debe registrar pacientes con documento de identidad único, nombre legal completo, fecha de nacimiento, datos de contacto, contacto de emergencia y póliza de seguro. Se deben rechazar identificadores nacionales duplicados.
- **FR-02 (Anamnesis Médica y Alertas)**: El sistema debe registrar condiciones sistémicas (ej. diabetes, hipertensión, trastornos de coagulación), medicación actual y alergias, mostrando alertas clínicas de alta visibilidad antes de iniciar cualquier procedimiento.
- **FR-03 (Gestión de Consentimiento Informado)**: El sistema debe generar documentos de consentimiento informado específicos por procedimiento, capturar firma electrónica con marca de tiempo y bloquear la ejecución de procedimientos invasivos hasta contar con consentimiento válido.

### 3.2 Registro Clínico y Diagnóstico

- **FR-04 (Odontograma FDI)**: El sistema debe mantener un odontograma versionado utilizando numeración ISO 3950 (FDI) (permanente 11-48, temporal 51-85) y estados por superficie (Mesial, Distal, Oclusal/Incisal, Vestibular, Lingual/Palatina).
- **FR-05 (Periodontograma)**: El sistema debe registrar profundidad de sondaje en seis puntos, nivel del margen gingival, sangrado al sondaje, grado de furca y movilidad dental por evaluación periodontal.
- **FR-06 (Metadatos de Imágenes Diagnósticas)**: El sistema debe asociar radiografías periapicales, panorámicas y CBCT a los encuentros clínicos mediante hashes de integridad (SHA-256) y referencias a almacenamiento cifrado.

### 3.3 Planificación de Tratamientos y Ejecución de Procedimientos

- **FR-07 (Catálogo Estandarizado de Procedimientos)**: El sistema debe mantener un catálogo configurable de procedimientos en todas las especialidades (preventiva, operatoria, endodoncia, periodoncia, prostodoncia, ortodoncia, cirugía oral, odontopediatría) con código estándar, duración estimada y tarifa base.
- **FR-08 (Planes de Tratamiento Multifase)**: El sistema debe permitir crear planes de tratamiento secuenciados vinculados a hallazgos del odontograma, calcular presupuestos totales y registrar la aceptación del paciente por fase.
- **FR-09 (Encuentro Clínico y Notas SOAP)**: El sistema debe registrar encuentros clínicos (Subjetivo, Objetivo, Análisis, Plan), procedimientos ejecutados, insumos consumidos y firma digital del profesional. Los encuentros firmados serán inmutables; las correcciones requieren una nota aclaratoria (addendum).
- **FR-10 (Prescripciones Digitales)**: El sistema debe generar fórmulas médicas estructuradas con dosis, frecuencia, duración y validación cruzada contra alergias registradas en la HCE.

### 3.4 Agenda y Gestión de Operatorios

- **FR-11 (Agenda de Odontólogos y Sillones)**: El sistema debe programar citas asignando paciente, profesional y sillón odontológico, impidiendo reservas simultáneas sobre un mismo profesional o sillón.
- **FR-12 (Máquina de Estados de Cita)**: El sistema debe hacer cumplir las transiciones válidas: `Scheduled -> Confirmed -> CheckedIn -> InProgress -> Completed` o `Cancelled` / `NoShow`, registrando marcas de tiempo y motivo de cancelación.

### 3.5 Facturación, Seguros y Control Financiero

- **FR-13 (Facturación Automatizada)**: El sistema debe generar facturas detalladas a partir de procedimientos completados o ítems aprobados del plan de tratamiento, aplicando impuestos, descuentos y porcentajes de cobertura de aseguradoras.
- **FR-14 (Pagos Mixtos y Parciales)**: El sistema debe soportar múltiples medios de pago (efectivo, tarjeta, transferencia bancaria, giro de aseguradora) y control de abonos sobre una misma factura.

### 3.6 Inventario y Trazabilidad de Esterilización

- **FR-15 (Control de Insumos por Lote)**: El sistema debe controlar consumibles odontológicos por SKU, número de lote, fecha de vencimiento y stock mínimo, descontando existencias al finalizar el procedimiento.
- **FR-16 (Registros de Esterilización en Autoclave)**: El sistema debe registrar ciclos de esterilización (equipo autoclave, código de lote, temperatura, presión, resultado de indicador biológico) y vincular los paquetes estériles al encuentro clínico.

## 4. Requisitos No Funcionales (ISO/IEC 25010)

| Categoría | ID | Requisito | Criterio de Verificación |
| :--- | :--- | :--- | :--- |
| **Eficiencia de Desempeño** | NFR-01 | El tiempo de respuesta p95 del API para consultas clínicas y agenda no debe superar 250 ms bajo 200 usuarios concurrentes. | Prueba de carga (k6) |
| **Fiabilidad** | NFR-02 | La disponibilidad del sistema será al menos del 99.9% en horario operativo, con pérdida de datos cero en transacciones confirmadas (RPO = 0). | Simulacro de respaldo y recuperación |
| **Seguridad** | NFR-03 | Todo tráfico de HCE usará TLS 1.3; las columnas sensibles PII/PHI y adjuntos estarán cifrados en reposo (AES-256). | Auditoría de seguridad / OWASP ASVS |
| **Seguridad** | NFR-04 | Toda lectura, escritura y exportación clínica debe emitir una entrada inmutable de auditoría con actor, fecha UTC, IP y diferencia. | Prueba de integración |
| **Mantenibilidad** | NFR-05 | La lógica de dominio debe alcanzar al menos 85% de cobertura de pruebas unitarias sin dependencias de infraestructura. | Compuerta de cobertura en CI |
| **Usabilidad / A11y** | NFR-06 | Las interfaces web cumplirán WCAG 2.1 Nivel AA y permitirán navegación completa por teclado en el registro clínico. | Auditoría de accesibilidad |
| **Portabilidad** | NFR-07 | Los servicios se ejecutarán en contenedores compatibles con OCI y migraciones de base de datos deterministas. | Prueba de compilación de contenedor |
