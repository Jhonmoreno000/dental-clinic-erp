# Especificación de Casos de Uso

Este documento detalla los casos de uso clínicos y operativos principales trazados hacia la Especificación de Requisitos de Software (`docs/02-srs-requirements.md`).

---

## UC-01: Registrar Paciente y Anamnesis Médica

- **Actor Principal**: Recepcionista (ACT-04) / Odontólogo (ACT-02)
- **Trazabilidad**: FR-01, FR-02, NFR-03, NFR-04
- **Precondiciones**: El actor está autenticado y posee el permiso `patients:write`.
- **Flujo Principal**:
  1. El actor ingresa los datos demográficos del paciente (nombre legal, documento de identidad, fecha de nacimiento, contacto).
  2. El sistema valida la unicidad del documento de identidad y el formato de los campos.
  3. El sistema crea el registro `Patient` e inicializa el perfil `MedicalHistory`.
  4. El actor registra alergias, patologías crónicas y medicación actual.
  5. El sistema marca alertas sistémicas de alto riesgo (ej. alergia a penicilina, terapia anticoagulante) y registra el evento de auditoría.
- **Flujos Alternos**:
  - *A1 (Paciente Menor de Edad)*: El sistema exige identificación y contacto del representante o tutor legal antes de guardar.
- **Flujos de Excepción**:
  - *E1 (Documento Duplicado)*: El sistema rechaza la creación con HTTP 409 Conflict y retorna la referencia del registro existente.
- **Postcondiciones**: La HCE del paciente queda activa y disponible para agendamiento y atención clínica.

---

## UC-02: Programar Cita con Detección de Conflictos

- **Actor Principal**: Recepcionista (ACT-04)
- **Trazabilidad**: FR-11, FR-12, NFR-01
- **Precondiciones**: Paciente registrado; agenda del profesional y sillones operatorios configurados.
- **Flujo Principal**:
  1. El actor selecciona paciente, profesional, tipo de procedimiento (para derivar duración base) y fecha/hora deseada.
  2. El sistema consulta la disponibilidad del profesional y la ocupación de sillones.
  3. El actor selecciona un bloque horario disponible y un sillón operatorio.
  4. El sistema crea la cita en estado `Scheduled` aplicando validación transaccional contra traslapes.
- **Flujos de Excepción**:
  - *E1 (Colisión de Horario)*: Si otra transacción reserva el profesional o el sillón concurrentemente, el sistema rechaza con HTTP 409 Conflict y solicita actualizar disponibilidad.
- **Postcondiciones**: La cita queda persistida y visible en la agenda clínica.

---

## UC-03: Realizar Examen Odontológico y Actualizar Odontograma

- **Actor Principal**: Odontólogo / Especialista (ACT-02)
- **Trazabilidad**: FR-02, FR-04, FR-05, FR-06, NFR-04
- **Precondiciones**: La cita se encuentra en estado `CheckedIn` o `InProgress`; el profesional está asignado.
- **Flujo Principal**:
  1. El sistema despliega las alertas médicas del paciente (alergias, condiciones sistémicas).
  2. El profesional inspecciona el odontograma FDI actual y el periodontograma.
  3. El profesional registra nuevos hallazgos por órgano dental y superficie (ej. caries en 36-MO, corona existente en 11).
  4. El profesional adjunta metadatos de radiografías diagnósticas e ingresa las notas de evaluación SOAP.
  5. El sistema guarda una nueva instantánea inmutable del odontograma vinculada al encuentro clínico.
- **Postcondiciones**: La línea base clínica actualizada queda almacenada y disponible para planificación de tratamiento.

---

## UC-04: Crear y Aprobar Plan de Tratamiento Multifase

- **Actor Principal**: Odontólogo / Especialista (ACT-02)
- **Trazabilidad**: FR-07, FR-08
- **Precondiciones**: El paciente cuenta con HCE activa y hallazgos diagnósticos registrados.
- **Flujo Principal**:
  1. El profesional selecciona procedimientos del catálogo estandarizado y los asocia a dientes/superficies o arcadas.
  2. El profesional organiza los ítems en fases clínicas (ej. Fase 1: Urgencias/Endodoncia, Fase 2: Operatoria, Fase 3: Rehabilitación Oral).
  3. El sistema calcula tarifas detalladas, descuentos aplicables y cobertura estimada de seguro.
  4. El paciente revisa y acepta el plan de tratamiento (total o por fase).
  5. El sistema transiciona el estado del plan de tratamiento a `Approved`.
- **Flujos Alternos**:
  - *A1 (Plan Alternativo)*: El profesional crea una opción alternativa (ej. implante frente a puente fijo) para comparación del paciente.
- **Postcondiciones**: Los procedimientos aprobados quedan habilitados para agendamiento y ejecución.

---

## UC-05: Ejecutar Procedimiento Clínico con Consentimiento y Esterilización

- **Actor Principal**: Odontólogo / Especialista (ACT-02), Auxiliar Dental (ACT-03)
- **Trazabilidad**: FR-03, FR-09, FR-15, FR-16, NFR-04
- **Precondiciones**: La cita está en `InProgress`; si el procedimiento es invasivo, debe existir un `InformedConsent` firmado.
- **Flujo Principal**:
  1. El sistema verifica la existencia de consentimiento informado válido para procedimientos invasivos.
  2. El auxiliar registra o escanea el código de lote de esterilización del paquete de instrumental utilizado.
  3. El odontólogo ejecuta el procedimiento y registra notas clínicas, anestésico/dosis e insumos consumidos.
  4. El odontólogo firma digitalmente el encuentro clínico.
  5. El sistema bloquea el encuentro como inmutable, descuenta los lotes de inventario consumidos, actualiza el odontograma y marca el ítem del plan como `Completed`.
- **Flujos de Excepción**:
  - *E1 (Consentimiento Faltante)*: El sistema bloquea el cierre del encuentro hasta adjuntar el consentimiento firmado.
  - *E2 (Lote de Esterilización Vencido)*: El sistema rechaza el código de lote y alerta al auxiliar.
- **Postcondiciones**: El procedimiento queda documentado clínicamente, el inventario descontado y el evento de facturación emitido.

---

## UC-06: Generar Factura y Procesar Pago Mixto

- **Actor Principal**: Recepcionista (ACT-04) / Coordinador de Facturación (ACT-05)
- **Trazabilidad**: FR-13, FR-14, NFR-02, NFR-04
- **Precondiciones**: Existen procedimientos completados o ítems aprobados pendientes de cobro.
- **Flujo Principal**:
  1. El sistema agrupa los procedimientos completados no facturados en un borrador de factura.
  2. El actor verifica el cálculo de impuestos y la distribución de copago de aseguradora.
  3. El actor emite formalmente la factura (estado `Issued`).
  4. El actor registra uno o más pagos (ej. abono parcial con tarjeta más saldo pendiente de aseguradora).
  5. El sistema actualiza el saldo de la factura y transiciona su estado a `PartiallyPaid` o `Paid`.
- **Flujos de Excepción**:
  - *E1 (Sobre-pago)*: El sistema rechaza montos que superen el saldo pendiente de la factura.
- **Postcondiciones**: El libro financiero y el estado de cuenta del paciente quedan actualizados con pista de auditoría completa.
